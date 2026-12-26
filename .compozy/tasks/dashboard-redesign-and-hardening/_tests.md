# Matriz de Testes — `dashboard-redesign-and-hardening`

> Testes priorizam comportamento nas interfaces públicas (handlers, endpoints, componentes Vue e composables), sem acoplamento a detalhes internos.

---

## 1. Testes Unitários — Backend (`backend/Salto.Api.Tests`)

| ID | Camada | Caso de Teste | Critério (`CA-*`) |
|---|---|---|---|
| `TU-BE-01` | Application | `RequestLinkCreationHandler` retorna `ErrorKind = Validation` para URL vazia ou `> 2048` caracteres. | `CA-15` |
| `TU-BE-02` | Application | `RequestLinkCreationHandler` retorna `ErrorKind = QueueUnavailable` e marca `LinkRequest` como `Failed` quando `ILinkCreationPublisher.PublishAsync` retorna `false`. | `CA-15` |
| `TU-BE-03` | Application | `ListLinkRequestsHandler` retorna apenas solicitações `Pending` e `Failed` do usuário autenticado, excluindo `Completed` e respeitando o `Limit`. | `CA-06`, `CA-15` |
| `TU-BE-04` | Application | `RedirectHandler` retorna `Found` e não propaga exceção mesmo se `IClickEventPublisher.PublishAsync` lançar exceção inesperada. | `CA-15` |
| `TU-BE-05` | Security/Config | Validador de configuração JWT rejeita chave vazia ou com menos de 32 bytes e aceita chave com `>= 32` bytes. | `CA-15` |

## 2. Testes Unitários — Frontend (`frontend/tests`)

| ID | Alvo | Caso de Teste | Critério (`CA-*`) |
|---|---|---|---|
| `TU-FE-01` | `LinkCreateForm.spec.ts` | Impede envio quando URL está vazia exibindo erro inline (`aria-invalid="true"`); envia `POST /api/links` com valor trimado, mostra loading e emite `created` em `202`. | `CA-05` |
| `TU-FE-02` | `LinkCreateForm.spec.ts` | Exibe alerta `role="alert"` quando `POST /api/links` falha (`503` ou erro de rede) e reabilita o botão. | `CA-05` |
| `TU-FE-03` | `LinkCard.spec.ts` | Renderiza status, URL curta, URL longa, total de cliques e data de expiração; exibe estado `pending` sem botões de mutação; exibe motivo de erro em `failed`. | `CA-09` |
| `TU-FE-04` | `LinkCard.spec.ts` | Desabilita botões de ação quando `busy=true`; copia URL curta e atualiza label para `Copiado`; emite `toggle`, `remove` e `inspectClicks`. | `CA-09`, `CA-10`, `CA-11` |
| `TU-FE-05` | `LinksDashboard.spec.ts` | Filtra por texto (código/URL) e por status; exibe estado vazio com `Limpar filtros` quando filtro não casa; exibe erro com retry e lista completa quando filtros limpos. | `CA-08` |
| `TU-FE-06` | `LinkClicksDrawer.spec.ts` | Ao abrir, busca `GET /api/links/{code}/clicks`, renderiza cliques, carrega próxima página usando `nextBefore`, trata estado vazio/erro e fecha com `Escape` ou botão `Fechar`. | `CA-11`, `CA-12` |
| `TU-FE-07` | `ConfirmDialog.spec.ts` | Renderiza `role="dialog"` + `aria-modal="true"`, emite `confirm` e `cancel`, fecha com `Escape` quando não está em loading. | `CA-10` |
| `TU-FE-08` | `useSignalR.spec.ts` | Atualiza `status` (`connecting` → `connected` → `reconnecting` → `connected` / `disconnected`), chama `onReconnected` ao reconectar e trata falha no `start()` sem rejeição não tratada. | `CA-13` |
| `TU-FE-09` | Regressão Auth | Todos os testes existentes (`AuthForm`, `BaseButton`, `BaseInput`, `useApi`, `auth.spec`, `authValidation`) permanecem verdes. | `CA-04` |

## 3. Testes de Integração (`TI-*`)

| ID | Alvo | Cenário | Critério (`CA-*`) |
|---|---|---|---|
| `TI-01` | API (`LinksController`) | `POST /api/links` retorna `503` quando publisher falha e `400` quando URL é vazia; `GET /api/links/requests` retorna `401` sem token e `200` com `pending`/`failed` do usuário autenticado. | `CA-06`, `CA-15` |
| `TI-02` | Worker (`ClickWorker`) | Lote com múltiplos códigos distintos e cliques duplicados (`click_id` repetido) atualiza `link_stats` em uma única operação sem N+1 e sem dupla contagem. | `CA-14` |
| `TI-03` | Worker (`ClickWorker`) | Queda simulada de conexão/canal RabbitMQ aciona reconexão no loop sem encerrar o serviço nem tentar `Ack` em canal antigo. | `CA-14` |
| `TI-04` | Nginx | `nginx -t` valida `infra/nginx/default.conf` sem zona ociosa e mantendo proxy `/api/`, `/hubs/`, `/swagger` e redirect `^/[0-9A-Za-z]{7}$`. | `CA-16` |

## 4. Verificação E2E / Visual (`E2E-*`)

| ID | Viewport / Cenário | Verificação | Critério (`CA-*`) |
|---|---|---|---|
| `E2E-01` | Desktop `1280×800`, Tablet `768×1024`, Mobile `375×812` | Dashboard (`/`) renderiza sem overflow horizontal, sem eyebrows/sombras legadas, contraste AA e foco visível; `/login` e `/register` sem regressão. | `CA-01`, `CA-02`, `CA-03`, `CA-04` |
| `E2E-02` | Fluxo assíncrono completo | Criar URL válida → aparece `Pendente` → transita para `Ativo` via SignalR → recarregar página mantém link; criar URL inválida (`abc`) → aparece `Pendente` → transita para `Falhou` com motivo e permanece visível após reload. | `CA-05`, `CA-06`, `CA-07` |
| `E2E-03` | Cliques + Drawer + Exclusão | Acessar `/{code}` → contador atualiza em tempo real → abrir drawer `Cliques` mostra o clique registrado → `Excluir` exige confirmação no modal e remove o link. | `CA-10`, `CA-11`, `CA-12`, `CA-13` |
