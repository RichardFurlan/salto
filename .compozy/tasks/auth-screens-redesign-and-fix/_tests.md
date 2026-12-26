# Matriz de Testes

**Spec:** [\_spec.md](file:///C:/Projetos/EncurtadorLink/.compozy/tasks/auth-screens-redesign-and-fix/_spec.md)  
**Critérios de Aceitação:** [\_user\_stories.md](file:///C:/Projetos/EncurtadorLink/.compozy/tasks/auth-screens-redesign-and-fix/_user_stories.md)

> **Princípio:** testar comportamento nas interfaces públicas (funções exportadas, props/emits/DOM renderizado dos componentes, rotas e contratos HTTP) sem acoplar testes a detalhes internos de implementação.

---

## 1. Infraestrutura de Testes (Frontend)
- Adicionar ao `frontend/package.json`: `vitest`, `@vue/test-utils`, `happy-dom` (e `@vitejs/plugin-vue` para compilar SFCs `.vue` nos testes de componente).
- Script: `"test": "vitest run"` em `frontend/package.json`.
- Build check obrigatório: `npm run generate` (valida resolução de auto-imports Nuxt, TypeScript e geração estática).

---

## 2. Casos de Teste

### Testes Unitários (`TU-*`) — Vitest

| ID | Alvo | Cenário | CA |
|---|---|---|---|
| **TU-01** | `utils/authValidation.ts` | `normalizeUsername` aplica `trim()` e `toLowerCase()` corretamente. | CA-06, CA-10 |
| **TU-02** | `utils/authValidation.ts` | `validateUsername` em modo `login` rejeita vazio/espaços e aceita qualquer string não vazia. | CA-05 |
| **TU-03** | `utils/authValidation.ts` | `validateUsername` em modo `register` rejeita `< 3` chars, `> 32` chars e caracteres inválidos (espaço, `@`, `!`), aceitando `[a-z0-9._-]`. | CA-10 |
| **TU-04** | `utils/authValidation.ts` | `validatePassword` em modo `register` rejeita vazio, `< 6` chars, só letras e só números; aceita ≥ 6 chars com letras e números. | CA-10 |
| **TU-05** | `composables/useApi.ts` | `request` retorna JSON parseado em `200`, `undefined` em `204`, extrai `ProblemDetails.detail` em `400`/`401`. | CA-06, CA-08, CA-11 |
| **TU-06** | `composables/useApi.ts` | `request` trata resposta HTML não-JSON (`502`/`504`/`429`) e erro de rede sem lançar `SyntaxError`, retornando erro amigável com `status`. | CA-16 |

### Testes de Integração / Componentes (`TI-*`) — Vitest + Vue Test Utils

| ID | Alvo | Cenário | CA |
|---|---|---|---|
| **TI-01** | `BaseInput.vue` | Renderiza `<label>` associado via `for`/`id`, atualiza `v-model`, exibe `error` com `aria-invalid="true"` e `aria-describedby`. | CA-02, CA-05 |
| **TI-02** | `BaseInput.vue` | Com `type="password"` e `showPasswordToggle`, clicar no botão alterna `input.type` entre `"password"` e `"text"` e atualiza `aria-pressed` e `aria-label`. | CA-13 |
| **TI-03** | `BaseButton.vue` | Quando `loading=true`, renderiza `<button disabled aria-busy="true">` e impede clique/submit duplicado. | CA-07 |
| **TI-04** | `AuthForm.vue` (login) | Submeter vazio não emite `submit` e exibe erros inline nos dois campos; submeter válido emite `submit` com `{ username: normalized, password }`. | CA-04, CA-05, CA-06 |
| **TI-05** | `AuthForm.vue` (register) | Submeter senha fraca (`"abcdef"` ou `"12345"`) ou usuário inválido (`"ab"`) bloqueia emissão de `submit` e mostra erros inline; válido emite `submit` com payload correto e usa `autocomplete="new-password"`. | CA-09, CA-10, CA-11 |
| **TI-06** | `AuthForm.vue` | Exibe `serverError` em elemento com `role="alert"`, desabilita inputs/botão quando `loading=true`, e renderiza link para `/register` (no login) ou `/login` (no register). | CA-04, CA-07, CA-08, CA-09, CA-12 |
| **TI-07** | `middleware/auth.ts` e `guest.ts` | `auth.ts` redireciona não autenticado para `/login`; `guest.ts` redireciona autenticado para `/`; nenhum gera loop quando o estado é compatível com a rota. | CA-15 |

### Testes E2E / Build & Verificação Visual (`E2E-*`)

| ID | Tipo | Cenário | CA |
|---|---|---|---|
| **E2E-01** | Build Nuxt | `npm run generate` em `frontend/` conclui com exit code `0` e sem warnings de componentes não resolvidos (`BaseInput`, `BaseButton`, `AuthForm`, `AuthShell`, `AppShell`, `LinkCreateForm`, `LinksDashboard`). | CA-01 |
| **E2E-02** | Browser (Desktop `1280x800` + Mobile `375x812`) | Abrir `/login` e `/register`: confirmar campos visíveis, toggle de senha, validação inline, navegação `<NuxtLink>` entre `/login` ↔ `/register`, zero erros no console, zero overflow horizontal e `:focus-visible` nítido. | CA-01, CA-02, CA-04, CA-09, CA-13, CA-14 |
| **E2E-03** | Fluxo real (com API rodando) | Cadastrar novo usuário em `/register` → redireciona para `/` com Dashboard renderizado (`AppShell`, `LinkCreateForm`, `LinksDashboard`) → sair → entrar em `/login` com o mesmo usuário → volta para `/`; tentar `/login` autenticado redireciona para `/`. | CA-03, CA-06, CA-11, CA-12, CA-15 |
