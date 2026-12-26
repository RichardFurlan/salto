# Design System — Salto (Redesign de Autenticação)

> **Escopo:** Este documento define a direção visual, tokens, estados de acessibilidade e arquitetura de layout do redesign completo das telas de autenticação (`/login` e `/register`) e dos átomos `BaseInput` / `BaseButton` do **Salto**, mantendo compatibilidade retroativa integral com o Dashboard (`/`).
>
> **Status da direção:** Direção fixada (pinned) por `_uiux.md` e pelo brief da spec `auth-screens-redesign-and-fix`. Nenhum arquivo de `frontend/` foi alterado nesta fatia (S1).

---

## 1. Modo e Direção Visual

- **Modo `impeccable`:** **Operate** com assinatura editorial/técnica de produto de infraestrutura (clareza, precisão, velocidade e confiança vêm antes de ornamento).
- **Anti-referência (substituída integralmente):** o visual anterior de autenticação — um único card branco solto em `background: linear-gradient(180deg, #f7f9fc 0%, #f0f4fb 100%)`, sem presença de marca, sem hierarquia de informação, com foco nativo cru e sem feedback inline.
- **Novo universo visual:** **Split-screen arquitetônico de alto contraste** sem card aninhado:
  - **Superfície de contexto (esquerda no desktop / cabeçalho compacto no mobile):** slate profundo (`#0F172A`) com tipografia clara (`#F8FAFC`), marca **Salto** e representação factual e estática do pipeline real do sistema (`POST /api/links → 202` → `RabbitMQ → Worker → PostgreSQL` → `SignalR /hubs/links` → `GET /{code} → Redis → 302`). Zero métricas inventadas, zero depoimentos, zero badges promocionais.
  - **Superfície de tarefa (direita no desktop / corpo principal no mobile):** branco puro (`#FFFFFF`) direto sobre a divisão estrutural, abrigando o formulário com medida confortável (`max-width: 400px`), hierarquia clara, espaçamento generoso e foco imediato na ação principal.
- **Disciplina `craft-floor.md` aplicada:**
  - **Elevação declarada uma única vez:** a superfície do formulário não usa sombra nem card flutuante sobre fundo colorido; a separação entre os dois painéis é feita pela própria mudança de plano tonal (`#0F172A` vs `#FFFFFF`).
  - **Sem eyebrow/kicker acima do `<h1>`:** o `craft-floor.md` proíbe labels kicker/eyebrow acima de headings. Embora `AuthShellProps` mantenha `eyebrow?: string` opcional por compatibilidade com `_dx.md`, `/login` e `/register` **não devem passar `eyebrow`**, iniciando a hierarquia direto no `<h1>`.
  - **Sem borda lateral colorida em caixas arredondadas:** alertas de API usam borda completa (`1px solid`), fundo tintado e ícone SVG uniforme (nunca `border-left` grosso).
  - **Sem texto com gradiente, sem glassmorphism/blur decorativo e sem grades de fundo decorativas.**
  - **Sem emojis ou glifos Unicode como ícones:** apenas SVGs inline com `stroke="currentColor"`, `stroke-width="1.75"`, `stroke-linecap="round"`, `stroke-linejoin="round"`.
  - **Monospace somente para código/rotas/dados técnicos:** tokens de endpoint (`POST /api/links`, `GET /{code}`, `/hubs/links`) usam monospace; labels, títulos, hints e botões permanecem em `DM Sans` / `Fraunces`.

---

## 2. Tokens de Cor e Verificação WCAG 2.1 AA

Todos os tokens das telas de autenticação devem ser isolados sob o prefixo `--auth-*` em `frontend/assets/css/main.css` (sem sobrescrever tokens do dashboard).

### 2.1 Superfície do Formulário (Clara)

| Token | Valor | Uso |
|---|---|---|
| `--auth-canvas` | `#FFFFFF` | Fundo da coluna do formulário e fundo padrão dos inputs |
| `--auth-surface-muted` | `#F1F5F9` | Fundo de input desabilitado |
| `--auth-ink` | `#0F172A` | Título `<h1>`, texto principal, ícone toggle em hover |
| `--auth-ink-soft` | `#334155` | Labels de campo (`Usuário`, `Senha`) |
| `--auth-muted` | `#475569` | Subtítulo, hints, texto secundário, ícone toggle padrão |
| `--auth-placeholder` | `#5B6779` | Placeholder de input |
| `--auth-border` | `#7B8798` | Borda padrão de input (WCAG 1.4.11 `>= 3:1`) |
| `--auth-border-hover` | `#475569` | Borda de input em hover |
| `--auth-border-subtle` | `#E2E8F0` | Divisórias puramente decorativas / borda de input disabled |
| `--auth-brand` | `#2457D6` | Botão principal, monograma `S`, borda de foco no input |
| `--auth-brand-hover` | `#1B43AB` | Hover do botão principal |
| `--auth-brand-active` | `#15368A` | Active do botão principal |
| `--auth-link` | `#1E47B0` | Links textuais (`Criar conta`, `Entrar`) |
| `--auth-focus-ring` | `#2457D6` | Outline de `:focus-visible` em fundo claro |
| `--auth-danger` | `#B42318` | Mensagem de erro inline de campo |
| `--auth-danger-text` | `#991B1B` | Texto do banner `role="alert"` |
| `--auth-danger-bg` | `#FEF3F2` | Fundo do banner `role="alert"` |
| `--auth-danger-border` | `#C4322B` | Borda de input inválido e borda do banner `role="alert"` |
| `--auth-ok-text` | `#14532D` | Texto semântico de sucesso (se necessário) |
| `--auth-ok-bg` | `#ECFDF5` | Fundo semântico de sucesso (se necessário) |

### 2.2 Painel de Marca / Contexto (Escuro)

| Token | Valor | Uso |
|---|---|---|
| `--auth-panel-bg` | `#0F172A` | Fundo do painel de marca/contexto |
| `--auth-panel-surface` | `#172033` | Superfície discreta dos blocos de código/rota no pipeline |
| `--auth-panel-border` | `#24324B` | Linha divisória estrutural interna do painel |
| `--auth-panel-ink` | `#F8FAFC` | Nome `Salto` e título factual do painel |
| `--auth-panel-muted` | `#CBD5E1` | Descrições de cada etapa do fluxo real |
| `--auth-panel-subtle` | `#94A3B8` | Tagline compacta e legenda de rodapé do painel |
| `--auth-panel-code` | `#E2E8F0` | Tokens de rota/fila em monospace no painel |
| `--auth-panel-accent` | `#93C5FD` | Ícones/conectores e `:focus-visible` sobre fundo escuro |

### 2.3 Tabela de Contraste Verificado (WCAG 2.1)

Valores calculados matematicamente pela fórmula de luminância relativa W3C:

| Par (foreground em background) | Razão | Mínimo exigido | Resultado |
|---|---|---|---|
| `#0F172A` em `#FFFFFF` (`--auth-ink`) | **17.85:1** | 4.5:1 | Passa (AAA) |
| `#334155` em `#FFFFFF` (`--auth-ink-soft`) | **10.35:1** | 4.5:1 | Passa (AAA) |
| `#475569` em `#FFFFFF` (`--auth-muted` / border hover / ícone senha) | **7.58:1** | 4.5:1 | Passa (AAA) |
| `#5B6779` em `#FFFFFF` (`--auth-placeholder`) | **5.74:1** | 4.5:1 | Passa (AA) |
| `#7B8798` em `#FFFFFF` (`--auth-border` de input) | **3.65:1** | 3.0:1 (UI) | Passa (AA) |
| `#475569` em `#F1F5F9` (texto input disabled) | **6.92:1** | — (legível) | Passa (AA) |
| `#1E47B0` em `#FFFFFF` (`--auth-link`) | **8.13:1** | 4.5:1 | Passa (AAA) |
| `#FFFFFF` em `#2457D6` (botão primário / marca `S`) | **6.16:1** | 4.5:1 | Passa (AA) |
| `#FFFFFF` em `#1B43AB` (botão primário hover) | **8.62:1** | 4.5:1 | Passa (AAA) |
| `#FFFFFF` em `#15368A` (botão primário active) | **10.90:1** | 4.5:1 | Passa (AAA) |
| `#B42318` em `#FFFFFF` (erro inline de campo) | **6.57:1** | 4.5:1 | Passa (AA) |
| `#991B1B` em `#FEF3F2` (texto alerta API) | **7.64:1** | 4.5:1 | Passa (AAA) |
| `#C4322B` em `#FFFFFF` (borda input inválido) | **5.47:1** | 3.0:1 (UI) | Passa (AA) |
| `#C4322B` em `#FEF3F2` (borda alerta API) | **5.03:1** | 3.0:1 (UI) | Passa (AA) |
| `#2457D6` em `#FFFFFF` (`--auth-focus-ring`) | **6.16:1** | 3.0:1 (UI) | Passa (AA) |
| `#F8FAFC` em `#0F172A` (`--auth-panel-ink`) | **17.06:1** | 4.5:1 | Passa (AAA) |
| `#CBD5E1` em `#0F172A` (`--auth-panel-muted`) | **12.02:1** | 4.5:1 | Passa (AAA) |
| `#94A3B8` em `#0F172A` (`--auth-panel-subtle`) | **6.96:1** | 4.5:1 | Passa (AA) |
| `#E2E8F0` em `#172033` (`--auth-panel-code`) | **13.20:1** | 4.5:1 | Passa (AAA) |
| `#93C5FD` em `#0F172A` (`--auth-panel-accent` / foco escuro) | **9.90:1** | 3.0:1 (UI) | Passa (AAA) |
| `#14532D` em `#ECFDF5` (`--auth-ok-text`) | **8.65:1** | 4.5:1 | Passa (AAA) |

---

## 3. Tipografia

- **Famílias mantidas do projeto** (já presentes em `frontend/nuxt.config.ts` linhas 16–19):
  - **Display (`--serif`):** `"Fraunces", Georgia, serif` — apenas para o `<h1>` da tela de autenticação e a frase editorial factual do painel esquerdo. Dá caráter editorial inequívoco em contraste com o produto técnico.
  - **UI / Corpo (`--font`):** `"DM Sans", system-ui, -apple-system, sans-serif` — labels, inputs, hints, erros, botões, links e descrições.
- **Família opcional recomendada (apenas para tokens técnicos no painel de contexto):**
  - **Mono (`--auth-mono`):** `"JetBrains Mono", ui-monospace, SFMono-Regular, Menlo, monospace` — usada **exclusivamente** nos identificadores arquiteturais (`POST /api/links`, `links.create`, `/hubs/links`, `GET /{code}`).
  - **Atualização exata para S3 em `frontend/nuxt.config.ts` (linhas 16–19), caso deseje carregar `JetBrains Mono`:**
    ```ts
    {
      rel: "stylesheet",
      href: "https://fonts.googleapis.com/css2?family=DM+Sans:opsz,wght@9..40,400;9..40,500;9..40,600;9..40,700&family=Fraunces:opsz,wght@9..144,500;9..144,600&family=JetBrains+Mono:wght@400;500&display=swap"
    }
    ```
    *Justificativa:* adiciona peso `700` ao `DM Sans` (usado no nome `Salto` e botões) e `JetBrains Mono` (`400;500`) para os tokens de arquitetura no painel escuro. Se `nuxt.config.ts` não for alterado, o fallback `ui-monospace, SFMono-Regular, Menlo, monospace` garante legibilidade imediata.

### Escala Tipográfica (`--auth-*`)

| Elemento | Família | Tamanho | Peso | Line-height | Tracking |
|---|---|---|---|---|---|
| Título do painel (`desktop`) | `Fraunces` | `clamp(1.75rem, 2.6vw, 2.25rem)` (28–36px) | `600` | `1.18` | `-0.02em` |
| Título da página (`h1`) | `Fraunces` | `clamp(1.75rem, 3vw, 2.125rem)` (28–34px) | `600` | `1.15` | `-0.02em` |
| Subtítulo da página | `DM Sans` | `0.9375rem` (15px) | `400` | `1.55` | `0` |
| Label de campo | `DM Sans` | `0.875rem` (14px) | `600` | `1.4` | `0` |
| Input (`value`/`placeholder`) | `DM Sans` | `0.9375rem` (15px) — **mínimo `16px` no mobile `< 960px` para evitar zoom automático no iOS** | `400` | `1.45` | `0` |
| Hint / erro inline | `DM Sans` | `0.8125rem` (13px) | `400` (`500` para erro) | `1.45` | `0` |
| Botão principal | `DM Sans` | `0.9375rem` (15px) | `600` | `1.2` | `0` |
| Link secundário | `DM Sans` | `0.875rem` (14px) | `400` / link `600` | `1.45` | `0` |
| Token técnico (painel) | `JetBrains Mono` | `0.75rem` (12px) | `500` | `1.4` | `0` |

- `text-wrap: balance;` aplicado nos títulos (`h1` e título do painel).
- `caret-color: var(--auth-brand);` nos inputs e `::selection` temado (`background: rgba(36, 87, 214, 0.16); color: #0F172A;`).

---

## 4. Espaçamento, Raios e Elevações

- **Unidade base:** escala de `4px` (`4, 8, 12, 16, 20, 24, 32, 40, 48px`).
- **Tokens:**
  - `--auth-radius-control: 10px` (inputs, botões, alerta de erro)
  - `--auth-radius-mark: 10px` (monograma `S`)
  - `--auth-radius-chip: 8px` (blocos de rota/fila no painel escuro)
  - `--auth-control-height: 46px` (garante `>= 44px` de alvo de toque em todos os viewports)
  - `--auth-tap-size: 44px` (botão toggle mostrar/ocultar senha: `44px × 44px`)
- **Elevação:** **zero sombra** na superfície do formulário e no painel lateral; a profundidade vem da mudança de plano tonal (`#0F172A` ↔ `#FFFFFF`) e bordas nítidas (`1px solid`). No máximo uma transição sutil de cor/borda nos estados interativos.
- **Ritmo vertical do formulário:**
  - Cabeçalho (`h1` + subtítulo): `gap: 8px`; margem inferior `28px`.
  - Entre campos (`Usuário` e `Senha`): `gap: 20px`.
  - Entre label → input → hint/erro: `gap: 6px`.
  - Alerta `role="alert"` (quando presente): acima do botão principal, `margin-top: 4px`.
  - Botão principal: `margin-top: 8px`.
  - Link secundário (`Não tem conta? Criar conta` / `Já tem conta? Entrar`): `margin-top: 24px`, alinhado ao centro ou à esquerda com `padding-block: 8px` (alvo confortável).

---

## 5. Estados Interativos e Acessibilidade (`:focus-visible`, Input, Button, Alert, Motion)

### 5.1 Foco por Teclado (`:focus-visible`)
- **Em fundo claro** (inputs, toggle de senha, botão principal, `<NuxtLink>`):
  ```css
  outline: 2px solid var(--auth-focus-ring);
  outline-offset: 2px;
  ```
- **Para `<input>`:** substituir `outline: none` puro por:
  ```css
  .auth-input:focus-visible {
    outline: 2px solid var(--auth-focus-ring);
    outline-offset: 1px;
    border-color: var(--auth-brand);
  }
  ```
  Quando inválido e focado: `outline-color: var(--auth-danger-border); border-color: var(--auth-danger-border);`.
- **Em fundo escuro** (qualquer link/controle futuro no painel): `outline: 2px solid var(--auth-panel-accent); outline-offset: 2px;`.

### 5.2 Estados de `BaseInput.vue`
| Estado | Visual e Semântica |
|---|---|
| `default` | Fundo `#FFFFFF`, borda `1px solid #7B8798`, texto `#0F172A`, placeholder `#5B6779`, altura mínima `46px`. |
| `hover` (não desabilitado) | Borda `#475569`. |
| `focus-visible` | Borda `#2457D6` + `outline: 2px solid #2457D6; outline-offset: 1px`. |
| `disabled` | Fundo `#F1F5F9`, borda `#E2E8F0`, texto `#475569`, `cursor: not-allowed`. |
| `error` | Borda `#C4322B`, `aria-invalid="true"`, `aria-describedby="${inputId}-error"`, mensagem de erro `#B42318` abaixo com `id="${inputId}-error"` e ícone SVG sutil (`14px`) opcional. |
| `hint` (sem erro) | `aria-describedby="${inputId}-hint"`, texto `#475569` `13px` abaixo com `id="${inputId}-hint"`. |
| `password` com `showPasswordToggle` | Wrapper `position: relative`; input recebe `padding-right: 48px` para que o texto digitado nunca fique sob o ícone; botão `type="button"` posicionado à direita com `width: 44px; height: 44px;`, `aria-pressed="true|false"`, `aria-label="Ocultar senha"|"Mostrar senha"`, ícone SVG de olho aberto/fechado (`18px`, `stroke-width="1.75"`), cor `#475569` (`#0F172A` no hover). |

### 5.3 Alerta Global de API (`role="alert"`)
- Renderizado **acima do botão principal** quando `serverError` não é vazio.
- Semântica: `role="alert"` e `aria-live="polite"`.
- Visual: fundo `#FEF3F2`, borda completa `1px solid #C4322B`, texto `#991B1B`, `border-radius: 10px`, `padding: 12px 14px`, layout flex com ícone SVG de alerta (`18px`, alinhado ao topo da primeira linha) e texto com `gap: 10px`.

### 5.4 Estados de `BaseButton.vue`
| Estado | Visual e Semântica |
|---|---|
| `default` (variant `primary`) | Fundo `#2457D6`, texto `#FFFFFF`, altura mínima `46px`, `border-radius: 10px`, `font-weight: 600`. |
| `hover` (não disabled) | Fundo `#1B43AB`. |
| `active` (não disabled) | Fundo `#15368A`, `transform: translateY(1px)`. |
| `focus-visible` | `outline: 2px solid #2457D6; outline-offset: 2px`. |
| `disabled` (sem loading) | `opacity: 0.6`, `cursor: not-allowed`. |
| `loading` | `disabled` + `aria-busy="true"`, spinner SVG/CSS circular (`16px × 16px`, `border: 2px solid rgba(255,255,255,0.35); border-top-color: #FFFFFF;`) com `margin-right: 8px`, label alterado (`Entrando...` / `Criando conta...`), sem `opacity` baixa demais que prejudique contraste (`opacity: 0.88`). |

### 5.5 Microinterações e `prefers-reduced-motion`
- Transições curtas e funcionais: `border-color 140ms ease`, `background-color 140ms ease`, `color 140ms ease`.
- Entrada sutil da coluna do formulário (opcional, único momento autoral): `opacity: 1` por padrão (nunca esconder conteúdo se JS/CSS falhar), no máximo leve deslocamento de `6px` em `240ms cubic-bezier(0.22, 1, 0.36, 1)`.
- Spinner do botão: rotação linear `700ms linear infinite`.
- Regra obrigatória:
  ```css
  @media (prefers-reduced-motion: reduce) {
    .auth-shell *,
    .auth-shell *::before,
    .auth-shell *::after {
      animation-duration: 0.01ms !important;
      animation-iteration-count: 1 !important;
      transition-duration: 0.01ms !important;
      scroll-behavior: auto !important;
    }
  }
  ```

---

## 6. Arquitetura de Layout Responsivo

### 6.1 Desktop (`>= 960px`)
- Container `.auth-shell`: `display: grid; grid-template-columns: minmax(380px, 44%) 1fr; min-height: 100dvh; width: 100%;` — ocupa a viewport inteira sem scroll vertical desnecessário em `1280×800`.
- **Coluna esquerda (`.auth-aside`):** fundo `#0F172A`, `padding: 48px clamp(32px, 5vw, 64px)`, flex column com `justify-content: space-between`:
  - **Topo:** marca **Salto** (monograma `S` `36px × 36px` `#2457D6` + nome `Salto` + legenda `Encurtador de links`).
  - **Centro:** frase factual curta em `Fraunces` (`"Links curtos com criação assíncrona e status em tempo real."`) + lista vertical limpa de 3 passos reais da arquitetura com conectores finos (`1px solid #24324B`) e tokens monospace:
    1. `POST /api/links → 202` — Pedido entra na fila (`links.create`) como pendente.
    2. `Worker → PostgreSQL` — Validação idempotente e criação do código curto.
    3. `SignalR → /hubs/links` — Painel atualizado e cliques agregados via Redis.
  - **Rodapé:** nota técnica discreta em `#94A3B8`: `"ASP.NET Core · RabbitMQ · Redis · PostgreSQL · Nuxt 3"`.
- **Coluna direita (`.auth-main`):** fundo `#FFFFFF`, `display: grid; place-items: center; padding: 48px 32px;`.
  - Bloco interno `.auth-panel`: `width: min(100%, 400px);`.

### 6.2 Tablet e Mobile (`< 960px`, verificado em `375×812`)
- `.auth-shell`: `display: flex; flex-direction: column; min-height: 100dvh;`.
- **Cabeçalho compacto (`.auth-aside`):** fundo `#0F172A`, `padding: 16px 20px;`. Exibe apenas a marca **Salto** (monograma `S` + nome + tagline curta em uma linha horizontal). O título editorial, a lista do pipeline e o rodapé técnico ficam ocultos (`display: none`) abaixo de `960px` para que o formulário inteiro (`<h1>`, campos, botão principal e link secundário) caiba **acima da dobra** em `375×812`.
- **Área do formulário (`.auth-main`):** `flex: 1; padding: 28px 20px 36px; display: block;` com `.auth-panel` centralizado (`width: min(100%, 420px); margin: 0 auto;`).
- **Garantias mobile:**
  - `font-size: 16px` nos inputs (evita zoom automático no Safari/iOS).
  - Alvos de toque `>= 44px` para inputs, toggle de senha, botão principal e link de alternância.
  - Zero overflow horizontal (`html, body { overflow-x: clip; }`, `scrollWidth <= clientWidth`).

---

## 7. Copy Final por Tela (100% factual, alinhada ao `_uiux.md`)

| Elemento | `/login` | `/register` |
|---|---|---|
| `<title>` | `Entrar · Salto` | `Criar conta · Salto` |
| Título (`h1`) | `Entrar na sua conta` | `Criar sua conta` |
| Subtítulo | `Acompanhe seus links encurtados e cliques em tempo real.` | `Escolha um usuário e uma senha para começar a encurtar links.` |
| Label Usuário | `Usuário` | `Usuário` |
| Placeholder Usuário | `seu.usuario` | `ex: ana.silva` |
| `autocomplete` Usuário | `username` | `username` |
| Hint Usuário | *(nenhum)* | `3 a 32 caracteres: letras, números, ponto, hífen ou _.` |
| Label Senha | `Senha` | `Senha` |
| Placeholder Senha | `Digite sua senha` | `Mínimo de 6 caracteres` |
| `autocomplete` Senha | `current-password` | `new-password` |
| Hint Senha | *(nenhum)* | `Use ao menos 6 caracteres combinando letras e números.` |
| Botão principal | `Entrar` (`Entrando...` em loading) | `Criar conta` (`Criando conta...` em loading) |
| Link secundário | `Não tem conta?` **Criar conta** → `/register` | `Já tem conta?` **Entrar** → `/login` |

---

## 8. Guia de Implementação para S3 (Contratos de Componentes)

- **`AuthShell.vue` (`frontend/components/templates/AuthShell.vue`):**
  - Props: `{ eyebrow?: string; title: string; subtitle: string }`.
  - Estrutura: `<div class="auth-shell">` com `<aside class="auth-aside" aria-label="Sobre o Salto">` e `<main class="auth-main">`.
  - No `<main>`, renderiza único `<h1>` (`title`), `<p class="auth-subtitle">` (`subtitle`) e `<slot />`. **Não renderiza kicker/eyebrow** acima do `<h1>` quando `eyebrow` não é passado (e `/login` e `/register` não devem passá-lo).
- **`AuthForm.vue` (`frontend/components/molecules/AuthForm.vue`):**
  - Props: `{ mode: 'login' | 'register'; loading?: boolean; serverError?: string }`.
  - Emits: `submit: [payload: { username: string; password: string }]`.
  - Usa `<form class="auth-form" novalidate @submit.prevent="onSubmit">`.
  - Integra `BaseInput` com `showPasswordToggle` no campo de senha, `BaseButton` com `block` e `:loading="loading"`.
  - Alerta global de API (`v-if="serverError"`) com `role="alert"` e `aria-live="polite"` posicionado **acima do botão principal**.
  - Rodapé com `<NuxtLink>` para `/register` (em `login`) ou `/login` (em `register`), com `:focus-visible` nítido e padding vertical confortável.
- **`BaseInput.vue` (`frontend/components/atoms/BaseInput.vue`):**
  - Usa `defineModel<string>({ default: '' })` e `useId()` (Vue 3.5).
  - Suporta `label`, `type`, `placeholder`, `hint`, `error`, `autocomplete`, `disabled`, `required`, `showPasswordToggle`.
  - Retrocompatível com `LinkCreateForm.vue` (que passa apenas `v-model`, `label`, `placeholder`, `autocomplete`).
  - Renderiza erro com `aria-invalid="true"` e `aria-describedby`, hint com `aria-describedby`, e toggle de senha acessível (`type="button"`, `aria-pressed`, `aria-label` dinâmico, `44px × 44px`).
- **`BaseButton.vue` (`frontend/components/atoms/BaseButton.vue`):**
  - Props: `{ variant?: 'primary' | 'ghost' | 'danger'; block?: boolean; disabled?: boolean; loading?: boolean; type?: 'button' | 'submit' | 'reset' }`.
  - `disabled` efetivo = `props.disabled || props.loading`; `aria-busy="true"` quando `loading`.
  - Spinner discreto quando `loading` + `:focus-visible` nítido.
  - Retrocompatível com `AppShell.vue` (`variant="ghost"`) e `LinkCreateForm.vue` (`type="submit" :disabled="loading"`).

---

## 9. Contrato de Compatibilidade com o Dashboard (PRESERVAÇÃO OBRIGATÓRIA)

Ao atualizar `frontend/assets/css/main.css` na fatia S3, os tokens e classes abaixo **DEVEM permanecer intactos** (com seus valores/comportamentos preservados) para que `pages/index.vue`, `AppShell.vue`, `LinkCreateForm.vue`, `LinksDashboard.vue` e `LinkCard.vue` continuem funcionando sem regressão visual:

- **Variáveis CSS obrigatórias em `:root`:**
  `--bg`, `--surface`, `--surface-soft`, `--ink`, `--muted`, `--line`, `--brand`, `--brand-2`, `--danger`, `--ok`, `--warn`, `--radius`, `--shadow`, `--font`, `--serif`.
- **Classes de layout e componentes obrigatórias:**
  `.page`, `.container`, `.topbar`, `.brand`, `.brand__mark`, `.brand__name`, `.brand__tag`, `.topbar__right`, `.hero`, `.hero--compact`, `.hero__title`, `.hero__accent`, `.hero__lead`, `.hero__stats`, `.mini-stat`, `.mini-stat__value`, `.mini-stat__label`, `.card`, `.card--soft`, `.eyebrow`, `.section-title`, `.muted`, `.small`, `.stack`, `.stack--tight`, `.field`, `.field__label`, `.field__input`, `.field__hint`, `.btn`, `.btn--primary`, `.btn--ghost`, `.btn--danger`, `.btn--block`, `.form-actions`, `.form-error`, `.section-head`, `.section-head__meta`, `.links-list`, `.link-card`, `.link-card--pending`, `.link-card__main`, `.link-card__top`, `.link-card__url`, `.short-url`, `.short-url--pending`, `.long-url`, `.copy-btn`, `.link-card__meta`, `.metric`, `.metric__value`, `.metric__label`, `.link-card__actions`, `.link-action`, `.link-action--danger`, `.badge`, `.badge--ok`, `.badge--warn`, `.badge--bad`, `.badge--neutral`, `.empty`, `.link-button`.
- **Isolamento do redesign:**
  - Todas as novas regras de autenticação vivem sob o namespace `.auth-*` (`.auth-shell`, `.auth-aside`, `.auth-main`, `.auth-panel`, `.auth-subtitle`, `.auth-form`, `.auth-alert`, `.auth-switch`, `.auth-pipeline`, `.auth-step`, etc.) e tokens `--auth-*`.
  - Melhorias em `.field` (ex.: `.field__control`, `.field__input--has-toggle`, `.field__toggle`, `.field__error`, `.field__input[aria-invalid="true"]`) e `.btn` (ex.: `.btn__spinner`, `:focus-visible`) devem ser estritamente aditivas e retrocompatíveis.
  - As regras antigas `.auth-page`, `.auth-card`, `.auth-brand` e `.auth-title` podem ser substituídas em S3 quando `AuthShell.vue` substituir o layout legado de `pages/login.vue`.
