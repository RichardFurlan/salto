# Spec: Correção Global de Auto-Import e Redesign das Telas de Autenticação

**Slug:** `auth-screens-redesign-and-fix`  
**Status:** Pronto para revisão do operador  
**Escopo principal:** Frontend (`Nuxt 3` + `Vue 3.5` + Atomic Design)  
**Skills obrigatórias na entrega:** `impeccable` (redesign completo: `init` → `PRODUCT.md` + `DESIGN.md` → `new-work` → `craft-floor.md` + verificação visual), `vue-best-practices`, `nuxt`, `clean-code-refactoring`, `vitest`

---

## Parte I — Produto (PRD)

### 1. Contexto e Problema
As telas de entrada do **Salto** (Login e Cadastro) estão completamente inoperantes em produção/dev:
- Nenhum campo de formulário (`Usuário` e `Senha`) é renderizado na tela.
- O botão principal (`Entrar` / `Cadastrar`) renderiza como texto estático sem ação de submit.
- O mesmo defeito estrutural impede a renderização correta dos componentes do painel principal (`AppShell`, `LinkCreateForm`, `LinksDashboard`).
- Visualmente, as telas de autenticação apresentam layout genérico sem hierarquia forte, outline nativo bruto no foco, ausência de feedback de validação inline, ausência de controle para visualizar senha e acoplamento de ambos os fluxos em uma única rota sem navegação dedicada.

### 2. Objetivo
1. **Restaurar 100% da funcionalidade** das telas de Login, Cadastro e do carregamento global de componentes Atomic Design no Nuxt 3.
2. **Entregar um redesign completo** das telas de autenticação (`/login` e `/register`) guiado pela skill `impeccable`, estabelecendo `PRODUCT.md` e `DESIGN.md` do Salto com craft visual, identidade clara de produto de infraestrutura/encurtamento em tempo real, acessibilidade WCAG AA e responsividade mobile-first.
3. **Alinhar UX e validação client-side** exatamente às regras reais do backend (`User.cs` e `RegisterHandler.cs`), eliminando submissões vazias, erros crípticos de rede/proxy e flashes de tela ao redirecionar usuários autenticados/não autenticados.

### 3. Público-Alvo e Jornada
- **Visitante não autenticado:** acessa `/` (redirecionado para `/login`), `/login` ou `/register`, cria conta ou entra em poucos segundos e cai direto no painel `/` com sessão persistida.
- **Usuário já autenticado:** ao acessar `/login` ou `/register`, é redirecionado imediatamente para `/` sem flash visual do formulário.

### 4. Escopo (In-Scope)
- Correção global do auto-import de componentes no `nuxt.config.ts` (`pathPrefix: false`).
- Criação de `PRODUCT.md` e `DESIGN.md` via workflow `impeccable` (`init` + `new-work`) para fundamentar o redesign das superfícies de autenticação.
- Rotas dedicadas `/login` (`pages/login.vue`) e `/register` (`pages/register.vue`) reutilizando a molécula `AuthForm.vue` e um template dedicado de autenticação (`AuthShell.vue` ou equivalente em `components/templates/`).
- Refatoração dos átomos `BaseInput.vue` (com `defineModel()`, `id`, erro inline, `aria-invalid`, `aria-describedby`, suporte a toggle de visibilidade de senha) e `BaseButton.vue` (estado de loading acessível, `:focus-visible`).
- Validação inline client-side alinhada ao backend:
  - Usuário: obrigatório, 3 a 32 caracteres, apenas letras, números, `.`, `-` ou `_` (normalizado com trim + lowercase no envio).
  - Senha: obrigatória; no cadastro, mínimo 6 caracteres contendo letras e números; sem campo "Confirmar senha".
- Tratamento seguro de respostas não-JSON (ex.: 502/504/429 HTML do Nginx) em `composables/useApi.ts`.
- Middlewares de rota Nuxt (`middleware/auth.ts` e `middleware/guest.ts`) para evitar flash de conteúdo protegido ou de telas de login.
- Suíte de testes automatizados de unidade/componentes (Vitest + Vue Test Utils) + verificação de build estático (`nuxt generate`) e verificação visual em browser (desktop e mobile).

### 5. Não-Objetivos (Out-of-Scope)
- Alterações em endpoints, regras de domínio ou contratos do backend (`Salto.Api` / `Salto.Worker`).
- Recuperação de senha ("Esqueci minha senha"), OAuth/social login, MFA ou campo "Confirmar senha".
- Redesign completo do Dashboard (`pages/index.vue`), `LinkCard.vue` ou `LinksDashboard.vue` — estes apenas voltam a funcionar plenamente com a correção do `nuxt.config.ts` e mantêm compatibilidade total com `BaseInput` e `BaseButton`.

### 6. Métricas de Sucesso
- Zero warnings de `Failed to resolve component` no console do browser ou no build `nuxt generate`.
- 100% dos fluxos de Login e Cadastro funcionais ponta a ponta contra `/api/auth/login` e `/api/auth/register`.
- 100% dos critérios `CA-01` a `CA-16` cobertos por testes automatizados passando.
- Aprovação visual em desktop (`1280x800`) e mobile (`375x812`) sem overflow horizontal, com contraste WCAG AA e `:focus-visible` consistente.

---

## Parte II — Especificação Técnica (Tech Spec)

### 1. Diagnóstico Técnico (Causa Raiz)
1. **`nuxt.config.ts` sem `pathPrefix: false`:** no Nuxt 3, `components/` com subdiretórios (`atoms/`, `molecules/`, `organisms/`, `templates/`) registra componentes com prefixo de pasta (`AtomsBaseInput`, `AtomsBaseButton`, `TemplatesAppShell`). O codebase inteiro referencia `<BaseInput>`, `<BaseButton>`, `<AppShell>`, `<LinkCreateForm>`, `<LinksDashboard>` sem prefixo, fazendo o Vue renderizar custom elements desconhecidos e inertes.
2. **`AuthForm.vue` órfão e com defeito:** `pages/login.vue` duplicou o markup de formulário em vez de consumir `components/molecules/AuthForm.vue`. Além disso, `AuthForm.vue` emite `$emit('submit')` sem payload na linha 2, deixando `onSubmit` inalcançável, e fixa `autocomplete="current-password"` mesmo no modo `register`.
3. **Reatividade e acessibilidade obsoletas nos átomos:** o projeto usa `vue: ^3.5.32`, mas `BaseInput.vue` usa padrão legado `modelValue` + `$emit`, sem `id`, sem `error`, sem `aria-invalid`/`aria-describedby` e sem suporte a mostrar/ocultar senha.
4. **Parsing frágil em `useApi.ts`:** `JSON.parse(text)` sem `try/catch` lança `SyntaxError` se o Nginx ou gateway retornar texto/HTML (502, 504, 429).
5. **Proteção de rotas tardia:** redirects via `onMounted` em `pages/login.vue` e `pages/index.vue` causam flash da UI antes do `router.replace`.

### 2. Arquitetura e Limites de Domínio (Frontend)
Seguindo **Atomic Design** + **Nuxt 3 SPA (`ssr: false`, `nitro.preset: 'static'`)**:
- **`utils/authValidation.ts` (lógica pura, sem dependência de Vue/DOM):** espelha as regras de `User.cs` e `RegisterHandler.cs` para validação determinística e testável unitariamente.
- **`components/atoms/`:**
  - `BaseInput.vue`: input reutilizável com `defineModel<string>()`, `useId()` (Vue 3.5), label, hint, mensagem de erro acessível (`aria-invalid`, `aria-describedby`), e botão opcional de toggle de visibilidade quando `type="password"` (`showPasswordToggle`).
  - `BaseButton.vue`: botão reutilizável com variantes (`primary`, `ghost`, `danger`), prop `loading`, `aria-busy`, `block`, mantendo compatibilidade retroativa com `AppShell.vue` e `LinkCreateForm.vue`.
- **`components/molecules/AuthForm.vue`:** formulário único reutilizado por `/login` e `/register`. Encapsula estado dos campos, validação inline (on blur/submit), feedback de erro de campo e erro global da API, e emite `submit` com payload tipado `{ username: string; password: string }`.
- **`components/templates/AuthShell.vue`:** shell visual redesenhado (via `impeccable`) que envolve as páginas de autenticação (`/login` e `/register`), garantindo layout consistente, identidade do Salto e responsividade.
- **`pages/login.vue` e `pages/register.vue`:** páginas finas com `definePageMeta({ middleware: 'guest' })`, que conectam `AuthForm` ao `useApi()` + `useAuth()` + `navigateTo('/')` e oferecem navegação entre `/login` e `/register` via `<NuxtLink>`.
- **`middleware/auth.ts` e `middleware/guest.ts`:** carregam `useAuth().load()` antes da renderização e redirecionam de forma síncrona (`navigateTo('/login', { replace: true })` ou `navigateTo('/', { replace: true })`). `pages/index.vue` passa a usar `definePageMeta({ middleware: 'auth' })`.
- **`composables/useApi.ts`:** parsing seguro de JSON com fallback legível para erros HTTP não-JSON e erros de rede (`TypeError` de `fetch`).

### 3. Contratos e Compatibilidade
- **Backend inalterado:** os endpoints existentes em `AuthController.cs` são mantidos exatamente como estão:
  - `POST /api/auth/login` → `200 { token, userId, username }` | `401 ProblemDetails`
  - `POST /api/auth/register` → `200 { token, userId, username }` | `400 ProblemDetails`
  - `GET /api/auth/me` → `200 { userId, username }` | `401`
- **Nginx SPA fallback:** `infra/nginx/default.conf` já possui `try_files $uri $uri/ /index.html;` em `location /`, garantindo que `/login` e `/register` funcionem tanto via navegação client-side quanto em reload direto (F5). Nota: `/login` (5 chars) e `/register` (8 chars) **não colidem** com o regex de redirect curto `^/[0-9A-Za-z]{7}$` (exatamente 7 chars).
- **Compatibilidade com Dashboard:** `BaseInput` e `BaseButton` mantêm compatibilidade total com `LinkCreateForm.vue`, `AppShell.vue` e `LinksDashboard.vue`. O CSS global em `assets/css/main.css` (ou módulos importados por ele) não pode quebrar classes existentes usadas no dashboard (`.topbar`, `.hero`, `.link-card`, `.badge`, `.card`, etc.).

### 4. Diretriz de Design (`impeccable`)
- Como ainda não existem `PRODUCT.md` nem `DESIGN.md` na raiz do projeto, a entrega deve executar o fluxo da skill `impeccable` para redesign completo:
  1. Criar `PRODUCT.md` (contexto real do Salto: encurtador de links assíncrono com tempo real) e `DESIGN.md` (sistema visual, tokens tipográficos, paleta, superfícies, estados, foco e ritmo).
  2. Aplicar o redesign completo nas telas `/login` e `/register` (e nos átomos `BaseInput` / `BaseButton` sem quebrar o dashboard), respeitando `reference/craft-floor.md`.
  3. Verificar visualmente as telas renderizadas em desktop e mobile, sem erros no console.

### 5. Riscos e Mitigações
| Risco | Impacto | Mitigação |
|---|---|---|
| Tokens/CSS do redesign quebrarem o layout do Dashboard (`index.vue`) | Alto | Isolar estilos específicos de autenticação (`.auth-*`) e preservar classes/tokens consumidos pelo dashboard, verificando visualmente `/` além de `/login` e `/register`. |
| Conflito de rota com regex de short code no Nginx (`^/[0-9A-Za-z]{7}$`) | Médio | `/login` (5 chars) e `/register` (8 chars) não batem com 7 chars; nunca criar rota de auth com exatamente 7 caracteres alfanuméricos. |
| Ausência de runner de testes no `frontend/package.json` | Médio | Adicionar `vitest`, `@vue/test-utils` e `happy-dom` como `devDependencies` com script `"test": "vitest run"` na fatia de infraestrutura de testes. |
| Redirect loop entre middleware `auth` e `guest` | Alto | `guest.ts` só redireciona se `isAuthenticated.value === true`; `auth.ts` só redireciona se `isAuthenticated.value === false`; ambos chamam `auth.load()` de forma idempotente. |

### 6. File References
- [nuxt.config.ts](file:///C:/Projetos/EncurtadorLink/frontend/nuxt.config.ts) — adicionar `components: [{ path: '~/components', pathPrefix: false }]`
- [package.json](file:///C:/Projetos/EncurtadorLink/frontend/package.json) — adicionar scripts/devDependencies de teste (`vitest`)
- [pages/login.vue](file:///C:/Projetos/EncurtadorLink/frontend/pages/login.vue) — refatorar para usar `AuthShell` + `AuthForm` + middleware `guest`
- `frontend/pages/register.vue` *(novo)* — rota dedicada de cadastro usando `AuthShell` + `AuthForm` + middleware `guest`
- [pages/index.vue](file:///C:/Projetos/EncurtadorLink/frontend/pages/index.vue) — adotar `definePageMeta({ middleware: 'auth' })`
- [components/molecules/AuthForm.vue](file:///C:/Projetos/EncurtadorLink/frontend/components/molecules/AuthForm.vue) — corrigir emissão de payload, integrar validação inline e toggle de senha
- [components/atoms/BaseInput.vue](file:///C:/Projetos/EncurtadorLink/frontend/components/atoms/BaseInput.vue) — modernizar com `defineModel()`, `useId()`, erro inline, ARIA e toggle de senha
- [components/atoms/BaseButton.vue](file:///C:/Projetos/EncurtadorLink/frontend/components/atoms/BaseButton.vue) — adicionar estado `loading` e `:focus-visible`
- `frontend/components/templates/AuthShell.vue` *(novo)* — template redesenhado das telas de autenticação
- `frontend/utils/authValidation.ts` *(novo)* — validação pura espelhando backend
- `frontend/middleware/auth.ts` *(novo)* e `frontend/middleware/guest.ts` *(novo)* — guards de rota
- [composables/useApi.ts](file:///C:/Projetos/EncurtadorLink/frontend/composables/useApi.ts) — parsing seguro de resposta não-JSON
- [assets/css/main.css](file:///C:/Projetos/EncurtadorLink/frontend/assets/css/main.css) — tokens e estilos do redesign preservando compatibilidade do dashboard
- [AuthController.cs](file:///C:/Projetos/EncurtadorLink/backend/Salto.Api/Api/Controllers/AuthController.cs) *(referência somente leitura)*
- [RegisterHandler.cs](file:///C:/Projetos/EncurtadorLink/backend/Salto.Api/Application/Auth/Commands/Register/RegisterHandler.cs) *(referência somente leitura)*
- [User.cs](file:///C:/Projetos/EncurtadorLink/backend/Salto.Api/Domain/Users/User.cs) *(referência somente leitura)*
- [default.conf](file:///C:/Projetos/EncurtadorLink/infra/nginx/default.conf) *(referência somente leitura)*
