# Agents.md

## Projeto
**Salto** — encurtador de links para estudo de arquitetura (CQRS, cache, mensageria, concorrência).

## Stack
- Backend: ASP.NET Core `net9.0` (API) + Worker (`BackgroundService`)
- Dados: PostgreSQL (host/local), Redis (cache), RabbitMQ (mensageria)
- Frontend: Nuxt 3 (SPA estática, `nuxt generate`) + Atomic Design
- Tempo real: SignalR (`/hubs/links`)
- Infra: Nginx (reverse proxy) + Docker Compose
- Load test: Go (`loadtest/`)

## Convenções
- Arquitetura hexagonal pragmática + CQRS (Commands/Queries). Sem MediatR.
- Domínio não referencia EF/Redis/RabbitMQ/SignalR.
- Entidades com `private set`; mutação por métodos de domínio.
- Handlers recebem dependências por portas (interfaces em `Application/Abstractions`).
- Controllers finos: autenticação/autorização + mapeamento HTTP.
- Criação de link é **assíncrona**: API valida forma mínima, persiste `LinkRequest` (pending) e publica comando no RabbitMQ; o worker valida/persiste o link e publica resultado; API notifica o front via SignalR.

## Fluxo de criação (assíncrono)
1. `POST /api/links` (autenticado) → cria `link_requests` (Pending) + publica `links.create` → retorna `202 { requestId }`.
2. Worker `LinkCreationWorker` consome `links.create`, valida URL/regra, cria `links` + `link_stats` (idempotente por `requestId`) e publica resultado em `links.result`.
3. API (`LinkResultConsumerService`) consome `links.result` e envia SignalR `linkCreated`/`linkCreationFailed` para o grupo do usuário.
4. Front atualiza o card de pendente → ativo/falho em tempo real.

## Fluxo de redirect/cliques
`GET /{code}` → Redis cache-aside → Postgres fallback → `302` → publica evento `clicks` (best-effort). Worker agrega em lote e atualiza `link_stats`, publica `linkStatsUpdated` (SignalR).

## Segurança
- Senha: hash PBKDF2-SHA256 com salt (nunca texto puro). **Não usar JWT para senha**.
- JWT: autenticação de API/SignalR (`Authorization: Bearer` / query `access_token` no hub).
- Usuário dono do link (`user_id` do token); sem `DemoUserId`.

## Como rodar
```powershell
docker compose up -d --build
# front: http://localhost:8080
# swagger: http://localhost:8080/swagger
```
Banco: PostgreSQL local (host). Ajuste `.env`.

## Testes
```powershell
cd backend
dotnet test Salto.sln
```

## Load test (Go)
```powershell
# criação assíncrona (precisa JWT)
go run ./cmd/loadtest create --base-url http://localhost:8080 --token <JWT> --url-template https://example.com/item/{n} --rate 100 --duration 30s --out requests.txt

# redirects/cliques
go run ./cmd/loadtest redirect --base-url http://localhost:8080 --codes Ab12xYz,De34FgH --rate 100 --duration 30s
```
Para validar "sem perda" na criação: compare `202 aceitos` com `count(*)` em `links`/`link_requests` após a fila drenar.

## Pastas úteis
- `backend/Salto.Api` (API)
- `backend/Salto.Worker` (consumidores)
- `frontend/` (Nuxt, Atomic Design em `components/atoms|molecules|organisms|templates`)
- `infra/nginx/default.conf`
- `loadtest/cmd/loadtest`
- `docs/adr`
