# Salto - Documentação

## Como rodar (local)
1. Configure `.env` (baseado em `.env.example`) com a connection string do PostgreSQL local.
2. Suba a stack:
   ```powershell
   docker compose up -d --build
   ```
3. Acesse:
   - Front: http://localhost:8080
   - Swagger: http://localhost:8080/swagger
   - Health: http://localhost:8080/api/health/ready
   - RabbitMQ: http://localhost:15672 (salto/salto)

## Fluxo de criação assíncrono
- `POST /api/links` retorna `202` com `requestId` (status pendente).
- Worker consome `links.create`, valida e grava no PostgreSQL.
- Resultado é publicado em `links.result` e a API notifica o front via SignalR (`/hubs/links`).
- O front atualiza o card de pendente para ativo/falho sem recarregar.

## Autenticação
- `POST /api/auth/register` `{ username, password }`
- `POST /api/auth/login` `{ username, password }`
- Senha: mínimo 6 caracteres, com letras e números. Armazenada como hash PBKDF2 (não reversível).
- JWT Bearer no header `Authorization`.

## Load test (Go)
Pré-requisito: obter um JWT (login no front ou via API).

Criar links (assíncrono, mede aceite 202):
```powershell
cd loadtest
go run ./cmd/loadtest create --base-url http://localhost:8080 --token "<JWT>" --url-template "https://example.com/item/{n}" --rate 100 --duration 30s --concurrency 200 --out requests.txt
```

Redirect/cliques (mede 3xx):
```powershell
go run ./cmd/loadtest redirect --base-url http://localhost:8080 --codes <code1>,<code2> --rate 100 --duration 30s --concurrency 200
```

### Como verificar "sem perda" (criação)
1. Conte quantos `202` o loadtest reportou.
2. Aguarde a fila drenar (RabbitMQ sem mensagens prontas / worker sem logs de processamento).
3. Confira no banco:
   ```sql
   select count(*) from link_requests where created_at > now() - interval '10 minutes';
   select count(*) from links where created_at > now() - interval '10 minutes';
   ```
4. Compare com o total aceito. Em caso de timeout no cliente, valide pelo `requestId` salvo em `requests.txt`.

## Nginx / limites
- `POST /api/links`: 150 req/s por IP (burst 100) — criação assíncrona.
- `/api/*` demais: 25 req/s por IP (burst 50).
- `GET /{code}` (redirect): **sem rate limit** (para medição de carga).
- `/hubs/links`: proxy WebSocket (SignalR).

## DBeaver não mostra o banco `salto`
- Edite a conexão → PostgreSQL → marque **Show all databases** → refresh.
- Ou altere o campo **Database** para `salto`.
- O `salto` já existe (migrations aplicadas); F5 sozinho não revela se a conexão estiver presa ao database `postgres`.
