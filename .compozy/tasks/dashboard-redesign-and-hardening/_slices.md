# Fatias de Entrega Paralela — `dashboard-redesign-and-hardening`

| Slice | Layer | Depends on | Scope | Spec refs |
|---|---|---|---|---|
| **S1** | `backend` | — | **API Hardening & Endpoint de Solicitações:** adicionar `ListLinkRequestsHandler` + `GET /api/links/requests`; tipar `RequestLinkErrorKind` em `RequestLinkCreationHandler` e `LinksController`; validar `Jwt:Key` (`>= 32` bytes) no `Program.cs`; proteger fire-and-forget em `RedirectHandler.PublishClick`; testes xUnit `TU-BE-01..05` e `TI-01`. | `_spec.md` §6, `_dx.md` §1, `CA-06`, `CA-15`, `TU-BE-01..05`, `TI-01` |
| **S2** | `backend` | — | **Worker & Nginx Hardening:** refatorar `ClickWorker.ExecuteAsync` com loop de reconexão e `Channel` isolado por conexão; eliminar N+1 em `ClickWorker.InsertClicksAsync` com SQL em lote (`unnest` + `JOIN links`); remover `zone=links_create` ociosa em `infra/nginx/default.conf`; validar `TI-02..04`. | `_spec.md` §6/§8, `CA-14`, `CA-16`, `TI-02..04` |
| **S3** | `frontend` | — | **Design System Unificado, SignalR & Componentes Base:** estender `DESIGN.md` e `frontend/assets/css/main.css` (tokens do Dashboard sem quebrar `--auth-*`/`.auth-*`, remover regra morta `.auth-card`); endurecer `useSignalR.ts` (`status` + `onReconnected` + erro de handshake tratado); criar `ConfirmDialog.vue` e `LinkClicksDrawer.vue`; testes `TU-FE-06..09`. *(Roda em paralelo a S1/S2 usando contratos de `_dx.md` com mocks.)* | `_spec.md` §6, `_dx.md` §2/§3, `_uiux.md` §1/§2.5/§2.6, `CA-01..04`, `CA-10..13`, `TU-FE-06..09` |
| **S4** | `frontend` | S3 | **Redesign do Dashboard & Integração de Fluxos:** redesenhar `AppShell.vue`, `pages/index.vue`, `LinkCreateForm.vue`, `LinksDashboard.vue`, `LinkCard.vue` e `StatusBadge.vue` (busca/filtro, expiração, busy por item, confirmação de exclusão, drawer de cliques, reconciliação com `GET /api/links/requests`); testes `TU-FE-01..05`. | `_dx.md` §1/§3, `_uiux.md` §2/§3/§4, `CA-01..13`, `TU-FE-01..05` |
| **S5** | `revisor` | S1, S2, S4 | **QA Gatekeeper, Testes E2E/Visuais & Commits:** rodar `dotnet test`, `npm test`, `nuxt generate`, validar `nginx -t`, verificar fluxos `E2E-01..03` (desktop/tablet/mobile + regressão `/login` e `/register`), aplicar checklist Clean Code (`<= 50` linhas, zero linhas em branco internas) e realizar commits atômicos após aprovação. | `_tests.md` (todos), `CA-01..16`, `E2E-01..03` |

## Paralelismo Recomendado
- **Onda 1 (paralela):** `S1` (`backend`), `S2` (`backend`) e `S3` (`frontend`) podem iniciar simultaneamente porque compartilham os contratos congelados em `_dx.md`.
- **Onda 2:** `S4` (`frontend`) integra os novos componentes de `S3` no Dashboard e pode finalizar/validar contra `S1` assim que integrado.
- **Onda 3:** `S5` (`revisor`) executa QA completo, evidências visuais e gate de aprovação.
