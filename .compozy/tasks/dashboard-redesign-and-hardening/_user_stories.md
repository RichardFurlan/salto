# User Stories & Critérios de Aceitação — `dashboard-redesign-and-hardening`

## US-01 — Paridade visual e hierarquia limpa no Dashboard
**Como** usuário autenticado do Salto,
**quero** que o Dashboard (`/`) siga a mesma linguagem visual limpa, legível e de alto contraste das telas de autenticação,
**para** operar meus links com clareza em desktop e mobile sem poluição visual.

- **CA-01:** O Dashboard usa cabeçalho estrutural escuro (`#0F172A`) com marca `Salto`, nome do usuário autenticado, indicador de status em tempo real e ação `Sair`, sem eyebrows/kickers acima de títulos e sem cards flutuantes com sombra pesada.
- **CA-02:** O resumo de métricas exibe totais reais (links, cliques agregados e pendentes) alinhados à hierarquia tipográfica (`Fraunces` + `DM Sans` + `JetBrains Mono`), com contraste mínimo WCAG 2.1 AA em todos os elementos e foco por teclado (`:focus-visible`) visível.
- **CA-03:** O layout adapta-se sem overflow horizontal nos viewports `1280×800`, `768×1024` e `375×812`, com alvos de toque `>= 44px` no mobile.
- **CA-04:** As telas `/login` e `/register` permanecem visual e funcionalmente intactas após a unificação de tokens CSS.

## US-02 — Criação assíncrona com feedback claro e sobrevivência a reload
**Como** usuário autenticado,
**quero** encurtar URLs com feedback de carregamento imediato e continuar vendo solicitações pendentes ou falhas mesmo se recarregar a página,
**para** acompanhar o processamento assíncrono sem perder o contexto do que enviei.

- **CA-05:** `LinkCreateForm` valida apenas campo vazio no cliente (mantendo validação completa de URL no worker para preservar o fluxo assíncrono `pending → failed`), exibe dica objetiva sobre o fluxo `POST /api/links → 202` e usa `BaseButton` com `:loading="loading"`.
- **CA-06:** Ao recarregar `/`, o frontend consulta `GET /api/links` e `GET /api/links/requests` e exibe solicitações `pending` e `failed` recentes do usuário sem duplicar links já materializados.
- **CA-07:** Quando o evento SignalR `linkCreated` ou `linkCreationFailed` chega, o card correspondente atualiza de `Pendente` para `Ativo` ou `Falhou` (exibindo o motivo) sem duplicar itens.

## US-03 — Busca, filtro por status e gestão segura de links
**Como** usuário com vários links criados,
**quero** buscar por código ou URL, filtrar por status, ver a data de expiração e confirmar antes de excluir,
**para** encontrar rapidamente meus links e evitar exclusões acidentais.

- **CA-08:** O painel oferece busca instantânea (case-insensitive por `code`, `shortUrl` ou `longUrl`) e filtro por status (`Todos`, `Ativos`, `Pendentes`, `Inativos`, `Expirados`, `Falhos`), com estado vazio dedicado quando o filtro não retorna resultados e ação `Limpar filtros`.
- **CA-09:** Cada `LinkCard` exibe status, URL curta (com botão `Copiar` + feedback acessível), URL longa, total de cliques, data de criação e data de expiração (`expiresAt`).
- **CA-10:** Clicar em `Excluir` abre confirmação explícita (`ConfirmDialog` acessível com foco gerenciado e suporte a `Esc`), e as ações `Ativar`/`Desativar`/`Excluir` bloqueiam cliques duplicados enquanto a requisição está em andamento (`busy` por item).

## US-04 — Detalhes de cliques por link
**Como** usuário autenticado,
**quero** inspecionar o histórico recente de cliques de qualquer link materializado,
**para** ver quando o link foi acessado, origem (`referrer`), país e `user-agent`.

- **CA-11:** Cada link materializado (com `code`) possui ação `Cliques` que abre um drawer lateral (`LinkClicksDrawer`) carregando `GET /api/links/{code}/clicks`.
- **CA-12:** O drawer trata estados de `loading`, `empty`, `error` (com botão `Tentar novamente`), exibe os cliques formatados e suporta paginação incremental (`Carregar mais`) quando `nextBefore` é retornado.

## US-05 — Resiliência de tempo real (SignalR)
**Como** usuário acompanhando cliques e criações ao vivo,
**quero** saber se a conexão em tempo real está ativa, reconectando ou offline, e ter meus dados sincronizados quando voltar,
**para** confiar nos números exibidos sem precisar dar F5 manual.

- **CA-13:** `useSignalR` reflete corretamente os estados `connected`, `reconnecting` e `disconnected` (incluindo falha no `start()` inicial sem erro não tratado) e aciona reconciliação automática (`GET /api/links` + `GET /api/links/requests`) ao reconectar.

## US-06 — Hardening técnico de Backend, Worker e Nginx
**Como** engenheiro mantendo o Salto,
**quero** eliminar N+1 no `ClickWorker`, garantir reconexão automática do worker, tipar erros do handler de criação, validar `Jwt:Key` no boot e proteger o publish de cliques no redirect,
**para** manter alta confiabilidade sob carga e falhas transitórias de infraestrutura.

- **CA-14:** `ClickWorker` reconecta automaticamente ao RabbitMQ em caso de queda ou indisponibilidade inicial (com backoff e canal/buffer isolados por tentativa) e atualiza `link_stats` em lote sem N+1.
- **CA-15:** `RequestLinkCreationHandler` retorna erro tipado (`RequestLinkErrorKind`) mapeado para `400` ou `503` em `LinksController`; `Program.cs` rejeita `Jwt:Key` ausente ou menor que 32 bytes no startup; `RedirectHandler.PublishClick` captura e registra qualquer exceção inesperada sem gerar `UnobservedTaskException`.
- **CA-16:** `infra/nginx/default.conf` remove a diretiva ociosa `zone=links_create` mantendo o comportamento de proxy e rate limit existente.
