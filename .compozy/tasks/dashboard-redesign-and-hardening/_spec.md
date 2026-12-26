# Spec — Dashboard Redesign & Codebase Hardening (`dashboard-redesign-and-hardening`)

## Parte I — Produto (PRD)

### 1. Contexto e Problema
As telas de autenticação (`/login` e `/register`) do **Salto** já foram modernizadas segundo o sistema visual **Operate / editorial-técnico** definido em `DESIGN.md`. Contudo, o **Dashboard (`/`)** permanece no layout legado (fundo `#f6f7fb`, cards com sombra, eyebrows em caixa alta, ações em texto sublinhado e tokens CSS antigos), criando uma ruptura visual evidente logo após o login.

Além da inconsistência visual, há lacunas reais de produto e código identificadas na auditoria do repositório:
- Funcionalidades já existentes no backend (`GET /api/links/{code}/clicks`, `expiresAt`, consulta de `link_requests`) não aparecem na UI.
- Solicitações `pending` existem apenas em memória no frontend e desaparecem ao recarregar a página ou em reconexões do SignalR.
- Ações destrutivas (`Excluir`) executam sem confirmação e sem proteção contra clique duplo.
- No backend/worker, existem gargalos de SQL N+1 no `ClickWorker`, ausência de loop de reconexão no `ClickWorker`, classificação frágil de `503` por substring em `LinksController`, ausência de validação de `Jwt:Key` no startup, fire-and-forget sem guarda em `RedirectHandler` e zona `limit_req_zone` ociosa no Nginx.

### 2. Objetivos
1. **Unificar a experiência visual** do Dashboard (`/`) com o Design System de `DESIGN.md` (slate profundo `#0F172A`, superfície limpa `#FFFFFF`, `Fraunces` + `DM Sans` + `JetBrains Mono`, sem eyebrows/kickers, sem sombras flutuantes, contraste WCAG 2.1 AA).
2. **Completar a operação diária de links no Dashboard:**
   - Drawer/painel de detalhes de cliques (`GET /api/links/{code}/clicks`) com paginação incremental (`Carregar mais`).
   - Busca textual (por código curto ou URL de destino) e filtro por status (`Todos`, `Ativos`, `Pendentes`, `Inativos`, `Expirados`, `Falhos`).
   - Exibição de data de expiração (`expiresAt`), confirmação explícita antes de excluir e estado `busy` por item.
   - Indicador de tempo real (`Conectado`, `Reconectando`, `Offline`) com reconciliação automática ao reconectar.
   - Persistência visual de solicitações `pending`/`failed` recentes após reload da página via `GET /api/links/requests`.
3. **Endurecer backend, worker e Nginx** mantendo 100% da arquitetura hexagonal + CQRS e a criação assíncrona demonstrável (`POST /api/links → 202`, validação completa de URL no worker).

### 3. Escopo (In-Scope)
- **Frontend (`/`)**: redesign de `AppShell.vue`, `pages/index.vue`, `LinkCreateForm.vue`, `LinksDashboard.vue`, `LinkCard.vue`, `StatusBadge.vue`; novos componentes `LinkClicksDrawer.vue` e `ConfirmDialog.vue`; hardening de `useSignalR.ts`; unificação de tokens CSS em `frontend/assets/css/main.css` preservando `/login` e `/register`; cobertura de testes Vitest para dashboard, formulário, cards, drawer e `useSignalR`.
- **Backend API**:
  - Novo endpoint `GET /api/links/requests` retornando solicitações recentes (`pending`/`failed`) do usuário autenticado para sobreviver a reload.
  - Tipagem explícita de erro (`RequestLinkErrorKind`) em `RequestLinkResult`, eliminando `Contains("enfileirar")` no `LinksController`.
  - Validação de `Jwt:Key` no startup (`Program.cs`) exigindo chave não-vazia com mínimo de 32 bytes.
  - Guarda de exceção/log em `RedirectHandler.PublishClick` para evitar `UnobservedTaskException`.
- **Backend Worker**:
  - Loop de reconexão com backoff em `ClickWorker.ExecuteAsync` (paridade com `LinkCreationWorker`).
  - Eliminação do N+1 em `ClickWorker.InsertClicksAsync` usando SQL em lote (`unnest` + `JOIN links`) dentro da transação.
- **Infra (Nginx)**: remover `limit_req_zone ... zone=links_create` ociosa em `infra/nginx/default.conf`.
- **Documentação de Design**: estender `DESIGN.md` documentando os tokens unificados (`--salto-*`) e padrões do Dashboard.

### 4. Não-Objetivos (Out-of-Scope)
- Alterar o fluxo ou layout de `/login` e `/register` (já entregues e validados em `auth-screens-redesign-and-fix`).
- Bloquear formato de URL com `400` síncrono na API: a validação mínima na API (`não-vazia` + `<= 2048` chars) e validação completa no `LinkCreationWorker` são mantidas intencionalmente para demonstrar o fluxo assíncrono `pending → failed` via SignalR.
- Gráficos complexos de séries temporais, aliases customizados, paginação server-side de `GET /api/links` além do limite atual ou particionamento da tabela `clicks`.
- OAuth, recuperação de senha ou edição da URL de destino de um link já criado.

### 5. Linguagem Ubíqua (Domínio)
| Termo | Definição |
|---|---|
| **Link** | Recurso materializado na tabela `links` com código Base62 de 7 caracteres, URL de destino, dono (`user_id`), status (`active`, `inactive`, `expired`) e expiração (`expiresAt`). |
| **Solicitação (`LinkRequest`)** | Intenção assíncrona registrada em `link_requests` ao chamar `POST /api/links`; transita de `pending` para `completed` (materializando um `Link`) ou `failed` (com motivo). |
| **Clique (`Click`)** | Evento de redirecionamento registrado via RabbitMQ (`clicks.write`) contendo `clickId`, `clickedAt`, `referrer`, `userAgent` e `country`, agregado em `link_stats.total_clicks`. |
| **Reconciliação** | Recarga silenciosa de `GET /api/links` e `GET /api/links/requests` ao conectar/reconectar o SignalR para garantir consistência eventual na UI. |

---

## Parte II — Especificação Técnica (Tech Spec)

### 6. Arquitetura e Fronteiras
O projeto segue **Arquitetura Hexagonal Pragmática + CQRS explícito** (sem MediatR):
- **Domain (`Salto.Api/Domain`)**: zero referências a EF Core, Redis, RabbitMQ ou SignalR. Nenhuma quebra de invariantes.
- **Application (`Salto.Api/Application`)**:
  - `RequestLinkCreationHandler`: retorna `RequestLinkResult` com `RequestLinkErrorKind` (`None`, `Validation`, `QueueUnavailable`).
  - Nova query `ListLinkRequestsHandler` (`ListLinkRequestsQuery(Guid UserId, int Limit = 20)`) usando a porta existente `ILinkRequestRepository.ListByUserAsync`. Filtra para retornar apenas `Pending` e `Failed` recentes (evitando duplicar `Completed` já presentes em `links`).
  - `RedirectHandler.PublishClick`: encapsula o disparo em método `async void` / `Task` observado com `try/catch` logando `LogWarning` sem bloquear o retorno `302`.
- **Api (`Salto.Api/Api`)**:
  - `LinksController`: adiciona `GET /api/links/requests` delegando para `ListLinkRequestsHandler`; mapeia `RequestLinkErrorKind.QueueUnavailable → 503` e `Validation → 400`.
  - `Program.cs`: valida `jwt.Key` no boot (`Encoding.UTF8.GetByteCount(jwt.Key) < 32` lança `InvalidOperationException` clara antes de `app.Run()`).
- **Worker (`Salto.Worker`)**:
  - `ClickWorker.ExecuteAsync`: envolve conexão, canal, consumo e leitura de lotes em `while (!stoppingToken.IsCancellationRequested)` com backoff de 3s em falhas transitórias, recriando o `Channel<ReceivedClick>` ou limpando adequadamente por conexão.
  - `ClickWorker.InsertClicksAsync`: substitui o `foreach` N+1 por uma única instrução SQL parametrizada com `unnest(@codes::text[], @counts::int[])` que faz `INSERT INTO link_stats ... ON CONFLICT DO UPDATE` com `JOIN links` e retorna `(user_id, link_code, total_clicks)` em um único roundtrip.
- **Frontend (`frontend/`)**:
  - Atomic Design mantido em `components/atoms|molecules|organisms|templates`.
  - `useSignalR`: expõe `status: Ref<'disconnected' | 'connecting' | 'connected' | 'reconnecting'>` além de `connected: ComputedRef<boolean>` (retrocompatível), registra `onreconnecting`, `onreconnected` (disparando callback `onReconnected`) e trata falha inicial de `start()` sem unhandled rejection.
  - `pages/index.vue`: carrega `GET /api/links` e `GET /api/links/requests` em paralelo, mesclando pendentes/falhos com links ativos (deduplicando por `requestId` e `code`).

### 7. Compatibilidade e Retrocompatibilidade
- **Endpoints existentes**: `POST /api/links`, `GET /api/links`, `GET /api/links/{code}`, `PATCH /api/links/{code}`, `DELETE /api/links/{code}`, `GET /api/links/{code}/clicks`, `GET /api/links/requests/{requestId}` e `GET /{code}` preservam 100% de seus contratos atuais (sem breaking changes para o `loadtest` em Go nem para consumidores existentes).
- **Telas `/login` e `/register`**: todos os tokens `--auth-*` e classes `.auth-*` permanecem intactos; a remoção de `.auth-card` no `@media (max-width: 560px)` remove apenas regra morta.
- **Testes existentes**: todos os testes em `backend/Salto.Api.Tests` e `frontend/tests` devem continuar passando integralmente.

### 8. Riscos e Mitigações
| Risco | Impacto | Mitigação |
|---|---|---|
| Regressão visual em `/login` ou `/register` ao unificar CSS | Alto | Manter `--auth-*` e `.auth-*` isolados; validar screenshots desktop e mobile das 3 rotas (`/login`, `/register`, `/`) no QA. |
| Duplicação de item na lista quando `linkCreated` chega junto com `GET /api/links/requests` | Médio | Deduplicar por `requestId` e por `code`; `GET /api/links/requests` retorna apenas `pending` e `failed`. |
| `ClickWorker` ficar com mensagens antigas no `Channel` após reconexão RabbitMQ | Alto | Instanciar o `Channel<ReceivedClick>` dentro do escopo de cada conexão no loop de reconexão para nunca enviar `BasicAck`/`BasicNack` de um canal fechado. |
| `Jwt:Key` curta em ambientes locais antigos | Médio | `.env.example` já usa chave de 55 chars (`dev-only-change-me-to-a-long-random-secret-key-32+chars`); mensagem de erro no startup explica claramente o mínimo de 32 bytes. |

### 9. File References
- Backend API:
  - `backend/Salto.Api/Program.cs`
  - `backend/Salto.Api/Api/Controllers/LinksController.cs`
  - `backend/Salto.Api/Application/Links/Commands/RequestLink/RequestLinkCreationHandler.cs`
  - `backend/Salto.Api/Application/Links/Queries/ListLinkRequests/ListLinkRequestsHandler.cs` (novo)
  - `backend/Salto.Api/Application/Links/Queries/Redirect/RedirectHandler.cs`
  - `backend/Salto.Api/Application/Links/Common/LinkDtos.cs`
  - `backend/Salto.Api.Tests/DomainAndHandlersTests.cs`
- Backend Worker:
  - `backend/Salto.Worker/ClickWorker.cs`
- Infra:
  - `infra/nginx/default.conf`
- Frontend:
  - `frontend/assets/css/main.css`
  - `frontend/composables/useSignalR.ts`
  - `frontend/pages/index.vue`
  - `frontend/components/templates/AppShell.vue`
  - `frontend/components/molecules/LinkCreateForm.vue`
  - `frontend/components/molecules/LinkCard.vue`
  - `frontend/components/molecules/ConfirmDialog.vue` (novo)
  - `frontend/components/organisms/LinksDashboard.vue`
  - `frontend/components/organisms/LinkClicksDrawer.vue` (novo)
  - `frontend/components/atoms/StatusBadge.vue`
  - `DESIGN.md`
