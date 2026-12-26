# Especificação UI/UX — `dashboard-redesign-and-hardening`

## 1. Direção Visual (Extensão de `DESIGN.md`)
- **Sistema único:** o Dashboard (`/`) adota integralmente o modo **Operate** editorial/técnico já estabelecido em `DESIGN.md` para `/login` e `/register`.
- **Regras rígidas de acabamento (`craft-floor`):**
  - **Zero eyebrows/kickers** acima de headings (`PAINEL`, `CRIAR LINK`, `SEUS LINKS` são removidos).
  - **Zero sombras flutuantes pesadas** (`box-shadow` removido de cards e stats; separação por plano tonal `#0F172A` / `#F8FAFC` / `#FFFFFF` e bordas nítidas `1px solid #E2E8F0`).
  - **Tipografia:** `Fraunces` apenas para o `<h1>` do cabeçalho da página; `DM Sans` para toda a UI; `JetBrains Mono` apenas para tokens técnicos (`POST /api/links → 202`, códigos curtos, URLs curtas, timestamps/países no drawer).
  - **Ícones:** exclusivamente SVGs inline com `stroke="currentColor"`, `stroke-width="1.75"`, `stroke-linecap="round"`, `stroke-linejoin="round"`. Zero emojis.
  - **Retrocompatibilidade:** todos os tokens `--auth-*` e classes `.auth-*` de `main.css` permanecem intactos para não regredir `/login` e `/register`.

---

## 2. Arquitetura de Tela — Dashboard (`/`)

### 2.1 Topbar (`AppShell.vue`)
- Faixa superior full-width em slate profundo (`#0F172A`), altura confortável (`64px`), borda inferior `1px solid #1E293B`.
- **Esquerda:** marca **Salto** (monograma `S` `34px × 34px` `#2457D6` + `Salto` em `#F8FAFC` + tagline sutil `Encurtador de links` em `#94A3B8` oculta em `< 560px`).
- **Direita:**
  - Indicador de tempo real compacto (ponto colorido + texto: `Tempo real` verde, `Reconectando...` âmbar, `Offline` neutro/vermelho).
  - Nome do usuário (`@username` ou `username` em `#CBD5E1`).
  - Botão `Sair` estilo ghost sobre fundo escuro (borda `#334155`, texto `#F8FAFC`, hover `#1E293B`, `:focus-visible` `#93C5FD`).

### 2.2 Cabeçalho da Página & Faixa de Métricas (`pages/index.vue`)
- Container principal `max-width: 1120px`, fundo de página `#F8FAFC`, padding generoso (`32px 24px 64px` desktop; `20px 16px 48px` mobile).
- **Linha de topo:** `<h1>` em `Fraunces` (`Seus links`) + descrição curta factual (`Criação assíncrona na fila e status atualizado em tempo real.`).
- **Faixa de KPIs integrada** (grid horizontal de 3 células separadas por `1px solid #E2E8F0` dentro de uma única barra branca `#FFFFFF` com borda `1px solid #E2E8F0`, `border-radius: 12px` — sem 3 caixas soltas com sombra):
  1. **Links** (`total` de links materializados + pendentes)
  2. **Cliques totais** (soma de `totalClicks`, `font-variant-numeric: tabular-nums`)
  3. **Na fila** (`pendingCount`, destaque âmbar somente quando `> 0`)

### 2.3 Formulário de Criação (`LinkCreateForm.vue`)
- Superfície branca (`#FFFFFF`), borda `1px solid #E2E8F0`, `border-radius: 12px`, padding `24px`.
- Título `<h2>` (`Encurtar nova URL`) + chip monospace discreto `POST /api/links → 202`.
- Layout horizontal no desktop (`>= 720px`): `BaseInput` (`URL de destino`, placeholder `https://exemplo.com/minha-pagina`, hint `Aceita URLs http/https. A validação completa acontece no worker.`) + `BaseButton` (`Encurtar`, `:loading="loading"`) alinhado à base do input; empilhado full-width no mobile.
- Erro de validação (campo vazio) aparece inline no `BaseInput`; erro HTTP/rede aparece em banner `role="alert"` (mesmo padrão `.auth-alert`).

### 2.4 Lista de Links (`LinksDashboard.vue` + `LinkCard.vue`)
- Superfície branca (`#FFFFFF`), borda `1px solid #E2E8F0`, `border-radius: 12px`, padding `24px`.
- **Cabeçalho da seção:** `<h2>` (`Links recentes`) + contagem filtrada + botão `Atualizar` (com ícone SVG discreto e estado disabled durante `loading`).
- **Toolbar de busca e filtros:**
  - Campo de busca (`Buscar por código ou URL...`, `aria-label="Buscar links"`).
  - Chips/botões de filtro (`Todos`, `Ativos`, `Pendentes`, `Inativos`, `Expirados`, `Falhos`) com `aria-pressed="true|false"` e contagem quando relevante.
- **Card de Link (`LinkCard.vue`):**
  - Borda `1px solid #E2E8F0`, fundo `#FFFFFF` (para `pending`: borda `#E5C97B`, fundo `#FFFDF5`; para `failed`: borda `#F3C4C0`, fundo `#FEF7F6`).
  - **Coluna principal:**
    - Linha superior: `StatusBadge` + data de criação + data de expiração (`Expira em DD/MM/AAAA`, quando existir `expiresAt`).
    - Linha de URL curta: link em `JetBrains Mono` (`#1E47B0`, sublinhado no hover) + botão `Copiar` (muda para `Copiado` com `aria-live="polite"` por 1.5s). Quando `pending`: texto monospace `Aguardando código do worker...`.
    - URL longa truncada com `title` completo.
    - Quando `failed`: alerta compacto inline com o motivo (`link.error`).
  - **Coluna de métricas e ações:**
    - Contador de cliques (`tabular-nums`).
    - Botões de ação com estilo claro e alvo confortável (`>= 36px` desktop, `>= 44px` mobile): `Cliques` (abre drawer), `Desativar`/`Ativar`, `Excluir` (tom danger). Todos ficam desabilitados quando `busy === true`.

### 2.5 Drawer de Cliques (`LinkClicksDrawer.vue`)
- Painel lateral à direita no desktop (`width: min(100vw, 480px)`), full-width/bottom-sheet no mobile, sobre backdrop escuro translúcido (`rgba(15, 23, 42, 0.45)`).
- Cabeçalho fixo com código curto em monospace, URL de destino resumida, total de cliques e botão `Fechar` (`44px × 44px`).
- Lista cronológica reversa de cliques exibindo: data/hora formatada (`pt-BR`), país (`country || '—'`), `referrer` (`Acesso direto` se nulo) e `userAgent` truncado com `title`.
- Rodapé com botão `Carregar mais` quando `nextBefore !== null`.

### 2.6 Confirmação de Exclusão (`ConfirmDialog.vue`)
- Modal compacto centralizado (`max-width: 420px`) com título `Excluir link?`, exibição do código/URL curta em monospace, aviso de que o redirecionamento será interrompido e ações `Cancelar` e `Excluir link` (danger, com `:loading`).

---

## 3. Estados Obrigatórios
| Componente | Vazio | Loading | Erro | Sucesso / Normal |
|---|---|---|---|---|
| `LinksDashboard` | Sem links: mensagem + foco no input de criação. Com filtro sem match: `Nenhum link corresponde aos filtros.` + botão `Limpar filtros`. | Skeleton/indicador discreto `Carregando links...` sem apagar lista já visível durante refresh. | Banner `role="alert"` com mensagem da API + botão `Tentar novamente`. | Lista ordenada com cards e filtros ativos. |
| `LinkCreateForm` | Input limpo com placeholder e hint. | Botão `Enfileirando...` com spinner + input disabled. | Erro inline (vazio) ou `role="alert"` (API 400/503/rede). | Limpa input e insere card `Pendente` no topo imediatamente. |
| `LinkClicksDrawer` | `Nenhum clique registrado ainda para este link.` | `Carregando cliques...` (e `Carregando...` no botão `Carregar mais`). | Banner `role="alert"` + botão `Tentar novamente`. | Lista de cliques + botão `Carregar mais` se `nextBefore`. |
| `AppShell` (SignalR) | — | `Conectando...` / `Reconectando...` (âmbar). | `Offline` (vermelho/neutro). | `Tempo real` (verde). |

---

## 4. Responsividade e Acessibilidade (WCAG 2.1 AA)
- **Breakpoints:** Desktop `>= 960px`, Tablet `600px–959px`, Mobile `< 600px` (validado em `1280×800`, `768×1024`, `375×812`).
- **Contraste mínimo:** `>= 4.5:1` para texto normal/badges/hints e `>= 3:1` para bordas, ícones e `:focus-visible`.
- **Teclado:** navegação integral via `Tab`/`Shift+Tab`, `Enter`/`Space`, `Escape` fecha `LinkClicksDrawer` e `ConfirmDialog`.
- **Movimento reduzido:** `@media (prefers-reduced-motion: reduce)` aplicado globalmente às transições do dashboard, drawer e spinners.
