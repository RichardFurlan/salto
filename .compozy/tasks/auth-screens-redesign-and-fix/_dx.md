# Contratos e Interfaces Públicas (DX)

**Spec:** [\_spec.md](file:///C:/Projetos/EncurtadorLink/.compozy/tasks/auth-screens-redesign-and-fix/_spec.md)

---

## 1. Contratos HTTP Existentes (Backend — somente consumo)

| Endpoint | Request Body | Sucesso | Erro |
|---|---|---|---|
| `POST /api/auth/login` | `{ "username": string, "password": string }` | `200 OK`: `{ "token": string, "userId": string, "username": string }` | `401 Unauthorized`: `ProblemDetails { title, detail, status }` |
| `POST /api/auth/register` | `{ "username": string, "password": string }` | `200 OK`: `{ "token": string, "userId": string, "username": string }` | `400 Bad Request`: `ProblemDetails { title, detail, status }` |
| `GET /api/auth/me` | Header `Authorization: Bearer <token>` | `200 OK`: `{ "userId": string, "username": string }` | `401 Unauthorized` |

---

## 2. Rotas do Frontend (Nuxt 3)

| Rota | Arquivo | Middleware | Descrição |
|---|---|---|---|
| `/login` | `frontend/pages/login.vue` | `guest` | Tela de login dedicada (`<AuthShell>` + `<AuthForm mode="login">`) |
| `/register` | `frontend/pages/register.vue` | `guest` | Tela de cadastro dedicada (`<AuthShell>` + `<AuthForm mode="register">`) |
| `/` | `frontend/pages/index.vue` | `auth` | Painel de links do usuário autenticado |

---

## 3. Validador Puro (`frontend/utils/authValidation.ts`)

```ts
export type AuthMode = "login" | "register";

export interface AuthFormValues {
  username: string;
  password: string;
}

export interface AuthFieldErrors {
  username?: string;
  password?: string;
}

export function normalizeUsername(value: string): string;
export function validateUsername(value: string, mode: AuthMode): string | undefined;
export function validatePassword(value: string, mode: AuthMode): string | undefined;
export function validateAuthForm(values: AuthFormValues, mode: AuthMode): AuthFieldErrors;
```

**Regras obrigatórias (espelhando `User.cs` e `RegisterHandler.cs`):**
- `normalizeUsername(value)`: `value.trim().toLowerCase()`.
- `validateUsername(value, mode)`:
  - Se `normalizeUsername(value).length === 0` → `"Informe seu nome de usuário."`
  - Se `mode === "register"`:
    - Comprimento `< 3` ou `> 32` → `"O usuário deve ter entre 3 e 32 caracteres."`
    - Regex `^[a-z0-9._-]+$` não casa → `"Use apenas letras, números, ponto, hífen ou underscore."`
- `validatePassword(value, mode)`:
  - Se `value.trim().length === 0` → `"Informe sua senha."`
  - Se `mode === "register"`:
    - `value.length < 6` → `"A senha deve ter no mínimo 6 caracteres."`
    - Deve conter pelo menos 1 letra (`/[A-Za-zÀ-ÿ]/`) e 1 dígito (`/\d/`) → `"A senha deve conter letras e números."`

---

## 4. Interfaces de Componentes (Vue 3.5 `<script setup lang="ts">`)

### `BaseInput.vue` (`frontend/components/atoms/BaseInput.vue`)
```ts
const model = defineModel<string>({ default: "" });

interface BaseInputProps {
  id?: string;
  label?: string;
  type?: "text" | "password" | "url" | "email";
  placeholder?: string;
  hint?: string;
  error?: string;
  autocomplete?: string;
  disabled?: boolean;
  required?: boolean;
  showPasswordToggle?: boolean;
}

defineEmits<{
  blur: [event: FocusEvent];
}>();
```
- Gera `inputId = props.id || useId()`.
- Quando `error` está preenchido: aplica `aria-invalid="true"` e conecta `aria-describedby` ao elemento de erro (`${inputId}-error`).
- Quando `hint` está preenchido (e sem erro): conecta `aria-describedby` ao hint (`${inputId}-hint`).
- Quando `type === "password"` e `showPasswordToggle === true`: renderiza botão interno `type="button"` com `aria-pressed` e `aria-label` (`"Mostrar senha"` / `"Ocultar senha"`).

### `BaseButton.vue` (`frontend/components/atoms/BaseButton.vue`)
```ts
interface BaseButtonProps {
  variant?: "primary" | "ghost" | "danger";
  block?: boolean;
  disabled?: boolean;
  loading?: boolean;
  type?: "button" | "submit" | "reset";
}
```
- `disabled` efetivo = `props.disabled || props.loading`.
- Expõe `aria-busy="true"` quando `loading` for `true`.

### `AuthForm.vue` (`frontend/components/molecules/AuthForm.vue`)
```ts
interface AuthFormProps {
  mode: "login" | "register";
  loading?: boolean;
  serverError?: string;
}

defineEmits<{
  submit: [payload: { username: string; password: string }];
}>();
```
- Executa `validateAuthForm` antes de emitir `submit`.
- Só emite `submit` quando não houver erros de campo, enviando `{ username: normalizeUsername(username), password }`.
- Revalida campo individual no `@blur` e limpa erro do campo ao digitar (quando já tocado).
- Renderiza `<NuxtLink :to="mode === 'login' ? '/register' : '/login'">` para alternância entre rotas.

### `AuthShell.vue` (`frontend/components/templates/AuthShell.vue`)
```ts
interface AuthShellProps {
  eyebrow?: string;
  title: string;
  subtitle: string;
}
```
- Fornece a estrutura visual redesenhada (painel de contexto/identidade do Salto + superfície do formulário via `<slot />`).

---

## 5. Composables e Middlewares

### `useApi.ts` (`frontend/composables/useApi.ts`)
- Mantém assinatura pública `request<T>(path: string, init?: RequestInit): Promise<T>`.
- Comportamento de erro garantido:
  - Resposta não-JSON com `!response.ok` → lança `Error` com `status = response.status` e mensagem legível (ex.: `"Serviço temporariamente indisponível. Tente novamente."` para 502/503/504, `"Muitas tentativas. Aguarde um instante."` para 429, ou `"Erro ${response.status}"`).
  - Erro de rede (`fetch` rejeita) → lança `Error("Não foi possível conectar ao servidor. Verifique sua conexão.")`.

### Middlewares (`frontend/middleware/`)
- `auth.ts`: chama `auth.load()`; se `!auth.isAuthenticated.value`, retorna `navigateTo('/login', { replace: true })`.
- `guest.ts`: chama `auth.load()`; se `auth.isAuthenticated.value`, retorna `navigateTo('/', { replace: true })`.

---

## 6. Configuração Nuxt (`frontend/nuxt.config.ts`)
```ts
components: [
  {
    path: "~/components",
    pathPrefix: false
  }
]
```
