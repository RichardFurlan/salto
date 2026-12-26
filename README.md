# Salto

Encurtador de links construído como projeto de estudo de arquitetura de software (CQRS, arquitetura hexagonal pragmática, cache-aside, mensageria assíncrona, processamento em lote, notificações em tempo real e testes de carga).

---

## Arquitetura

O backend segue **arquitetura hexagonal pragmática com CQRS explícito** (`Commands` e `Queries`, sem MediatR):

- **Domain (`Salto.Api/Domain`)**: entidades com `private set`, mutação via métodos de domínio e value objects. Sem dependências de EF Core, Redis, RabbitMQ ou SignalR.
- **Application (`Salto.Api/Application`)**: casos de uso separados em `Commands` e `Queries`, recebendo dependências via portas (`Application/Abstractions`).
- **Infrastructure (`Salto.Api/Infrastructure`)**: adapters concretos para PostgreSQL (EF Core / Npgsql), Redis (`StackExchange.Redis`), RabbitMQ (`RabbitMQ.Client`), hashing PBKDF2 e JWT.
- **API (`Salto.Api/Api`)**: controllers finos (autenticação/autorização e mapeamento HTTP) + hub SignalR (`/hubs/links`).
- **Worker (`Salto.Worker`)**: dois `BackgroundService` dedicados (`LinkCreationWorker` e `ClickWorker`) para tirar trabalho pesado/assíncrono do caminho HTTP.

### Fluxo real do sistema

```text
                        ┌──────────────────────────────────────────────────────┐
                        │                        Nginx (:8080)                 │
                        │  - Static SPA (Nuxt 3) em /                          │
                        │  - Rate limit: POST /api/links (150r/s), /api/* (25r/s)
                        │  - Sem rate limit: GET /{code}                       │
                        │  - WebSocket upgrade: /hubs/links                    │
                        └───────────┬──────────────────────────┬───────────────┘
                                    │ HTTP / WS                │ Static
                                    ▼                          ▼
                      ┌───────────────────────────┐     (SPA Vue 3 / Nuxt 3)
                      │         Salto.Api         │
                      │     (ASP.NET Core 9)      │
                      └──┬──────────┬──────────┬──┘
                         │          │          │
    [1. Criação async]   │          │          │   [2. Redirect / leitura]
    POST /api/links      │          │          │   GET /{code}
    1) Grava Pending     │          │          │   1) Cache-aside (link:{code})
       em link_requests  │          │          │   2) Miss/falha → PostgreSQL
    2) Publica comando   │          │          │   3) 302 Found (+ click async)
    3) Retorna 202       │          │          │
                         │          │          ▼
                         │          │   ┌──────────────┐
                         │          │   │    Redis     │ TTL 24h (±10% jitter)
                         │          │   │  (cache-aside)│ Negativo 60s (±10%)
                         │          │   └──────┬───────┘
                         │          │          │ miss / indisponível
                         ▼          ▼          ▼
                  ┌──────────────────────────────────────┐
                  │         PostgreSQL (host)            │
                  │  users | link_requests | links       │
                  │  link_stats | clicks                 │
                  └──────────────────▲───────────────────┘
                                     │
         ┌───────────────────────────┴───────────────────────────┐
         │                       RabbitMQ                        │
         │                                                       │
         │  links.create (DLQ: links.create.dlq)                 │
         │     ▲                                 │               │
         │     │ (API publica)                   ▼ (consome)     │
         │     │                         ┌────────────────────┐  │
         │     │                         │ LinkCreationWorker │  │
         │     │                         │ - valida URL       │  │
         │     │                         │ - gera base62 (7)  │  │
         │     │                         │ - tx idempotente   │  │
         │     │                         └─────────┬──────────┘  │
         │     │                                   │ publica     │
         │  clicks → clicks.write (DLQ: clicks.dead)             │
         │     ▲                                   │             │
         │     │ (API best-effort)                 ▼             │
         │     │                         ┌────────────────────┐  │
         │     │                         │    ClickWorker     │  │
         │     │                         │ - lote 200 ou 1s   │  │
         │     │                         │ - ON CONFLICT      │  │
         │     │                         │ - ack pós-commit   │  │
         │     │                         └─────────┬──────────┘  │
         │                                         │ publica     │
         │  links.result ──► links.result.api ◄────┘             │
         │   (created | failed | stats)                          │
         └─────────────────────────┬─────────────────────────────┘
                                   │ consome
                                   ▼
                     LinkResultConsumerService (API)
                                   │
                                   ▼ SignalR (/hubs/links, grupo user:{userId})
                   linkCreated | linkCreationFailed | linkStatsUpdated
```

### Detalhes dos fluxos principais

#### 1. Criação assíncrona de links
1. `POST /api/links` (autenticado via JWT) valida presença e tamanho da URL (máximo 2048 caracteres), cria um registro `Pending` em `link_requests`, publica `CreateLinkCommandMessage` na exchange/fila `links.create` e responde `202 Accepted` com `{ requestId, status: "pending", longUrl }`. Se o broker estiver indisponível, marca a requisição como `Failed` e responde `503`.
2. `LinkCreationWorker` consome `links.create`, valida a URL (`http`/`https`, host válido, sem `userinfo`), gera um código aleatório base62 de 7 caracteres (até 8 tentativas em caso de colisão) e persiste `links`, `link_stats` e atualização de `link_requests` (`Completed`) na mesma transação, de forma idempotente por `requestId`. Em caso de falha de validação ou colisão esgotada, marca `link_requests` como `Failed`.
3. O worker publica o resultado na exchange `links.result` (`links.result.created` ou `links.result.failed`).
4. `LinkResultConsumerService` (na API) consome `links.result.api` e envia `linkCreated` ou `linkCreationFailed` pelo SignalR (`/hubs/links`) para o grupo `user:{userId}`.
5. O frontend atualiza o card de pendente para ativo/falho em tempo real. Também é possível consultar o estado via `GET /api/links/requests/{requestId}`.

#### 2. Redirect e contabilização de cliques
1. `GET /{code}` valida o formato base62 de 7 caracteres e consulta o Redis (`link:{code}`).
2. **Cache-aside**:
   - Links ativos: TTL padrão de 24h (limitado ao tempo restante até `expires_at`) com jitter aleatório de ±10%.
   - Cache negativo (`NotFound`, `Inactive`, `Expired`): TTL de 60s com jitter de ±10%.
   - Em miss ou indisponibilidade do Redis, a API faz fallback para o PostgreSQL (degradação graciosa).
   - `PATCH /api/links/{code}` e `DELETE /api/links/{code}` invalidam `link:{code}` no Redis.
3. Retorna `302 Found` (com `Cache-Control: no-store`), `410 Gone` (inativo/expirado) ou `404 Not Found`.
4. Quando `302`, a API publica `ClickEvent` (`clickId`, `linkCode`, `clickedAt`, `referrer`, `userAgent`, `country` via header `CF-IPCountry`) na exchange `clicks` → fila `clicks.write` de forma assíncrona (best-effort; falha no RabbitMQ não impede o redirect).
5. `ClickWorker` acumula eventos em um `Channel<T>` limitado e processa em lotes (`RABBITMQ_BATCH_SIZE`, padrão 200 eventos, ou janela máxima de 1 segundo):
   - Insere em massa via `unnest(...) ON CONFLICT (click_id) DO NOTHING RETURNING link_code` (garante idempotência em entrega *at-least-once*).
   - Soma em `link_stats.total_clicks` apenas os cliques efetivamente inseridos.
   - Faz `ack` manual no RabbitMQ somente após o commit no PostgreSQL; payloads inválidos vão para a DLQ (`clicks.dead`).
   - Publica `salto.link.stats.v1` na exchange `links.result` (`links.result.stats`), entregue ao cliente conectado via evento SignalR `linkStatsUpdated`.

#### 3. Autenticação e segurança
- **Senhas**: mínimo 6 caracteres contendo letras e números. Armazenadas como hash **PBKDF2-SHA256** com salt aleatório de 16 bytes, 100.000 iterações e chave de 32 bytes (comparação em tempo constante via `CryptographicOperations.FixedTimeEquals`).
- **Usuários**: 3 a 32 caracteres (`a-z`, `0-9`, `.`, `-`, `_`), normalizados em minúsculas e únicos.
- **JWT**: emitido em `/api/auth/register` e `/api/auth/login`, enviado via `Authorization: Bearer <token>` nos endpoints REST e via query string `?access_token=<token>` na conexão ao `/hubs/links`. Todas as operações de links verificam posse pelo `user_id` do token.
- **Nginx**: cabeçalhos `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` e rate limit por IP (`POST /api/links`: 150 req/s burst 100; `/api/*`: 25 req/s burst 50; `GET /{code}`: sem rate limit).

---

## Stack

| Camada | Tecnologia | Observações |
|---|---|---|
| Reverse Proxy / Static | Nginx | Rate limit, WebSocket proxy (`/hubs/`), SPA estática |
| Frontend | Nuxt 3 + Vue 3 + `@microsoft/signalr` | Build estático (`nuxt generate`), Atomic Design, testes com Vitest + Vue Test Utils |
| API | ASP.NET Core 9 (`net9.0`) | Controllers, SignalR, Swagger/OpenAPI, EF Core + Npgsql |
| Worker | .NET 9 Generic Host (`net9.0`) | `LinkCreationWorker` e `ClickWorker` com Npgsql + RabbitMQ.Client |
| Banco de Dados | PostgreSQL (host local) | Migrations aplicadas automaticamente no startup da API (`DatabaseMigrator`) |
| Cache | Redis 7.4 (Docker) | Cache-aside com persistência AOF |
| Mensageria | RabbitMQ 4.1 Management (Docker) | Filas duráveis, DLQs e painel de gerenciamento (`:15672`) |
| Load Test | Go 1.22+ (stdlib) | CLI com modos `create` e `redirect`, sem omissão coordenada |
| Orquestração local | Docker Compose | Sobe `api`, `worker`, `nginx`, `redis` e `rabbitmq` |

---

## Estrutura do repositório

```text
EncurtadorLink/
├── compose.yaml                  # Stack Docker (api, worker, nginx, redis, rabbitmq)
├── .env.example                  # Modelo de variáveis de ambiente
├── AGENTS.md                     # Convenções e fluxos do projeto
├── DESIGN.md / PRODUCT.md        # Diretrizes de interface e produto
├── docs/
│   ├── README.md                 # Notas operacionais e consultas úteis
│   └── adr/                      # Architecture Decision Records (001–005, 007–013)
├── infra/
│   └── nginx/
│       ├── Dockerfile            # Multi-stage: build do Nuxt + imagem Nginx
│       └── default.conf          # Reverse proxy, rate limits e WebSocket SignalR
├── backend/
│   ├── Dockerfile                # Multi-stage com targets `api` e `worker`
│   ├── Salto.sln
│   ├── Salto.Api/
│   │   ├── Api/
│   │   │   ├── Controllers/      # AuthController, LinksController, RedirectController, SystemController
│   │   │   └── Hubs/             # LinksHub (/hubs/links)
│   │   ├── Application/          # Abstractions, Auth (Commands/Queries), Links (Commands/Queries), Options
│   │   ├── Domain/               # Links (Link, LinkCode, DestinationUrl, LinkRequest, LinkStats, Click) e Users
│   │   ├── Infrastructure/       # Postgres, Redis, Messaging (RabbitMQ + LinkResultConsumerService), Security
│   │   └── Migrations/           # Migrations EF Core
│   ├── Salto.Api.Tests/          # Testes xUnit de domínio e handlers
│   └── Salto.Worker/             # ClickWorker e LinkCreationWorker
├── frontend/
│   ├── components/               # Atomic Design: atoms/, molecules/, organisms/, templates/
│   ├── composables/              # useApi.ts, useAuth.ts, useSignalR.ts
│   ├── middleware/               # auth.ts, guest.ts
│   ├── pages/                    # index.vue, login.vue, register.vue
│   ├── utils/                    # authValidation.ts
│   └── tests/                    # Testes Vitest (components, composables, middleware, utils)
└── loadtest/
    ├── go.mod
    └── cmd/loadtest/main.go      # Gerador de carga em Go (modos `create` e `redirect`)
```

---

## Modelo de dados (PostgreSQL)

As migrations EF Core criam e mantêm as tabelas:

- `users`: `id (uuid PK)`, `username (varchar(32) unique)`, `password_hash (text)`, `created_at`.
- `link_requests`: `id (uuid PK)`, `user_id (uuid FK -> users)`, `long_url`, `status (Pending|Completed|Failed)`, `code (char(7))`, `error_message`, `created_at`, `updated_at`.
- `links`: `code (char(7) PK, check ^[0-9A-Za-z]{7}$)`, `long_url`, `user_id`, `created_at`, `expires_at` (padrão 365 dias), `is_active`.
- `link_stats`: `link_code (char(7) PK FK -> links ON DELETE CASCADE)`, `total_clicks (bigint)`, `updated_at`.
- `clicks`: `click_id (uuid PK)`, `link_code (char(7))`, `clicked_at`, `referrer`, `user_agent`, `country (char(2))` — propositalmente sem FK para `links` visando throughput de inserção em lote. Particionamento mensal permanece como evolução futura.

---

## Endpoints principais

### Auth (`/api/auth`)

| Método | Rota | Auth | Descrição |
|---|---|---|---|
| `POST` | `/api/auth/register` | Pública | Cadastra usuário `{ username, password }` e retorna `{ token, userId, username }` |
| `POST` | `/api/auth/login` | Pública | Autentica `{ username, password }` e retorna `{ token, userId, username }` |
| `GET` | `/api/auth/me` | JWT | Retorna `{ userId, username }` do token autenticado |

### Links, Requests e Clicks (`/api/links`)

| Método | Rota | Auth | Descrição |
|---|---|---|---|
| `POST` | `/api/links` | JWT | Solicita criação assíncrona `{ longUrl }` → `202 Accepted { requestId, status, longUrl }` |
| `GET` | `/api/links/requests/{requestId}` | JWT | Consulta status de uma solicitação (`pending`, `completed`, `failed`, `code`, `shortUrl`, `errorMessage`) |
| `GET` | `/api/links` | JWT | Lista links do usuário autenticado (mais recentes primeiro) |
| `GET` | `/api/links/{code}` | JWT | Retorna detalhes de um link e total de cliques |
| `PATCH` | `/api/links/{code}` | JWT | Ativa/desativa um link `{ isActive: true \| false }` e invalida cache no Redis |
| `DELETE` | `/api/links/{code}` | JWT | Remove um link e invalida cache no Redis (`204 No Content`) |
| `GET` | `/api/links/{code}/clicks` | JWT | Lista cliques recentes paginados por cursor (`?before=<iso>&limit=<n>`) |

### Redirect, Tempo Real, Saúde e Documentação

| Método / Protocolo | Rota | Auth | Descrição |
|---|---|---|---|
| `GET` | `/{code}` | Pública | Redirect `302 Found` (caminho crítico), `410 Gone` ou `404 Not Found` |
| `WS / SignalR` | `/hubs/links` | JWT (`?access_token=`) | Eventos em tempo real: `linkCreated`, `linkCreationFailed`, `linkStatsUpdated` |
| `GET` | `/api/health/live` | Pública | Liveness probe (`200 { status: "live" }`) |
| `GET` | `/api/health/ready` | Pública | Readiness probe (testa PostgreSQL, Redis e RabbitMQ; retorna `200` ou `503`) |
| `GET` | `/api/info` | Pública | Resumo da aplicação e estado das dependências |
| `GET` | `/swagger` | Pública | Swagger UI (OpenAPI JSON em `/swagger/v1/swagger.json`) |

---

## Pré-requisitos e configuração local

### Pré-requisitos
- **Docker** + **Docker Compose** (para subir API, Worker, Nginx, Redis e RabbitMQ)
- **PostgreSQL** rodando no host local (fora do Docker, conforme ADR-009) com um database criado (ex.: `salto`)
- Opcional para rodar testes/loadtest localmente fora dos containers:
  - **.NET 9 SDK** (testes do backend)
  - **Node.js 20+ / npm** (testes e dev do frontend)
  - **Go 1.22+** (execução do gerador de carga)

### Configuração (`.env`)
1. Copie `.env.example` para `.env`:
   ```powershell
   Copy-Item .env.example .env
   ```
   ```bash
   cp .env.example .env
   ```
2. Ajuste `POSTGRES_CONNECTION_STRING` apontando para o PostgreSQL no host (os containers usam `host.docker.internal` mapeado via `host-gateway`):
   ```env
   POSTGRES_CONNECTION_STRING=Host=host.docker.internal;Port=5432;Database=salto;Username=salto;Password=SUA_SENHA
   ```
3. Ajuste `JWT_KEY` (mínimo 32 caracteres) e, se necessário, portas/parâmetros de Redis e RabbitMQ (`HTTP_PORT`, `REDIS_PORT`, `RABBITMQ_PORT`, `RABBITMQ_MANAGEMENT_PORT`, `RABBITMQ_PREFETCH`, `RABBITMQ_BATCH_SIZE`).

> Nunca versione o arquivo `.env`. Apenas `.env.example` deve ser rastreado no Git.

---

## Como executar

### Subir a stack completa
```powershell
docker compose up -d --build
```

Serviços expostos por padrão:
- Frontend (SPA): `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- Readiness: `http://localhost:8080/api/health/ready`
- RabbitMQ Management: `http://localhost:15672` (usuário/senha definidos em `.env`, padrão `salto`/`salto`)

Para acompanhar logs:
```powershell
docker compose logs -f api worker
```

Para derrubar a stack:
```powershell
docker compose down
```

---

## Testes

### Backend (xUnit)
```powershell
cd backend
dotnet test Salto.sln
```

### Frontend (Vitest + Vue Test Utils)
```powershell
cd frontend
npm ci
npm test
```

---

## Teste de carga (Go)

O gerador em `loadtest/` usa apenas a biblioteca padrão do Go, agenda requisições a taxa constante (evitando omissão coordenada) e reporta total, sucessos, falhas, RPS real, p50/p95/p99 e distribuição por status HTTP.

### Modo `create` (criação assíncrona — mede aceite `202`)
Requer um token JWT obtido via `POST /api/auth/login` ou `POST /api/auth/register`:
```powershell
cd loadtest
go run ./cmd/loadtest create `
  --base-url http://localhost:8080 `
  --token "<JWT>" `
  --url-template "https://example.com/item/{n}" `
  --rate 100 `
  --duration 30s `
  --concurrency 200 `
  --out requests.txt
```

Para validar processamento sem perda após drenar a fila `links.create`:
```sql
SELECT status, count(*) FROM link_requests WHERE created_at > now() - interval '10 minutes' GROUP BY status;
SELECT count(*) FROM links WHERE created_at > now() - interval '10 minutes';
```
Compare o total de `202` reportados com o total persistido em `links` / `link_requests` (em caso de timeout no cliente, confira os `requestId` salvos em `requests.txt`).

### Modo `redirect` (leitura e cliques — mede `302`)
Suporta distribuição uniforme (`uniform`) ou hot key (`hot`, padrão 90% em um único código):
```powershell
cd loadtest
go run ./cmd/loadtest redirect `
  --base-url http://localhost:8080 `
  --codes Ab12xYz,De34FgH `
  --rate 100 `
  --duration 30s `
  --concurrency 200 `
  --distribution uniform
```

Exemplo com hot key:
```powershell
go run ./cmd/loadtest redirect `
  --base-url http://localhost:8080 `
  --codes Ab12xYz,De34FgH,Jk56LmN `
  --distribution hot `
  --hot-ratio 0.9 `
  --hot-code Ab12xYz `
  --rate 500 `
  --duration 30s
```

Flags adicionais em `redirect`: `--codes-file <arquivo>` (um código por linha) e `--timeout <duração>`.

---

## ADRs (Architecture Decision Records)

As decisões arquiteturais registradas estão em `docs/adr/`:

- [ADR-001: Código curto com 7 caracteres base62](docs/adr/001-codigo-7-caracteres-base62.md)
- [ADR-002: Geração aleatória de código (estratégia A)](docs/adr/002-geracao-aleatoria-codigo.md)
- [ADR-003: RabbitMQ para eventos de clique](docs/adr/003-rabbitmq-eventos-clique.md)
- [ADR-004: Redirect 302](docs/adr/004-redirect-302.md)
- [ADR-005: Cache-aside no Redis](docs/adr/005-cache-aside-redis.md)
- [ADR-007: Teste de carga em Go](docs/adr/007-loadtest-go.md)
- [ADR-008: Front em Nuxt 3 estático](docs/adr/008-nuxt-estatico.md)
- [ADR-009: PostgreSQL no host e Redis/RabbitMQ no Compose](docs/adr/009-postgres-host-compose.md)
- [ADR-010: Swagger/OpenAPI no backend](docs/adr/010-swagger.md)
- [ADR-011: Hexagonal pragmática com CQRS](docs/adr/011-hexagonal-pragmatica-cqrs.md)
- [ADR-012: Criação de link assíncrona com RabbitMQ + confirmação em tempo real](docs/adr/012-criacao-assincrona-rabbitmq-signalr.md)
- [ADR-013: Autenticação simples com hash de senha + JWT](docs/adr/013-auth-simples-jwt-hash-senha.md)

> Nota: ADR-006 (particionamento mensal de `clicks`) ainda não foi adotado no schema atual.
