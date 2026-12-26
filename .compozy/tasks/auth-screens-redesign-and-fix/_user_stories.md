# Histórias de Usuário e Critérios de Aceitação

**Spec:** [\_spec.md](file:///C:/Projetos/EncurtadorLink/.compozy/tasks/auth-screens-redesign-and-fix/_spec.md)

---

## US-01 — Resolução global de componentes Atomic Design
**Como** usuário do Salto,  
**quero** que todos os componentes de interface sejam carregados e renderizados corretamente pelo Nuxt 3,  
**para** conseguir interagir com os campos, botões e painéis da aplicação sem elementos ausentes ou quebrados.

- **CA-01:** `frontend/nuxt.config.ts` configura `components: [{ path: '~/components', pathPrefix: false }]`, fazendo com que `<BaseInput>`, `<BaseButton>`, `<BaseCard>`, `<StatusBadge>`, `<AuthForm>`, `<LinkCreateForm>`, `<LinkCard>`, `<LinksDashboard>`, `<AppShell>` e `<AuthShell>` sejam resolvidos sem warnings de componente desconhecido no console nem no `nuxt generate`.
- **CA-02:** Tanto `/login` quanto `/register` renderizam inputs nativos `<input>` visíveis e editáveis para Usuário e Senha, além de um `<button type="submit">` funcional e estilizado.
- **CA-03:** A página `/` (quando autenticada) renderiza `<AppShell>`, `<LinkCreateForm>` e `<LinksDashboard>` integralmente sem regressão visual ou funcional.

---

## US-02 — Login em rota dedicada (`/login`)
**Como** usuário já cadastrado,  
**quero** acessar `/login`, informar meu usuário e senha e entrar na minha conta,  
**para** visualizar e gerenciar meus links encurtados.

- **CA-04:** Ao acessar `/login`, o usuário vê o formulário de login redesenhado (via `AuthShell` + `AuthForm` com `mode="login"`), com `autocomplete="username"` no campo Usuário e `autocomplete="current-password"` no campo Senha, e um link `<NuxtLink to="/register">` para ir ao cadastro.
- **CA-05:** Ao submeter usuário ou senha vazios no login, o formulário bloqueia a requisição HTTP e exibe mensagens de erro inline associadas a cada campo (`aria-invalid="true"` e `aria-describedby`).
- **CA-06:** Ao submeter credenciais válidas, o frontend envia `POST /api/auth/login` com `{ username, password }` (usuário com `trim().toLowerCase()`), salva a sessão via `useAuth().setAuth(...)` e redireciona para `/`.
- **CA-07:** Enquanto a requisição está em andamento, o botão principal entra em estado `loading` (`disabled` + `aria-busy="true"`) e os inputs ficam desabilitados, impedindo envios duplicados.
- **CA-08:** Quando a API retorna `401` (ou outro erro), a mensagem retornada em `ProblemDetails.detail` (ou fallback amigável caso a resposta não seja JSON) é exibida em um alerta acessível (`role="alert"`), mantendo o usuário preenchido para correção.

---

## US-03 — Cadastro em rota dedicada (`/register`)
**Como** novo usuário,  
**quero** acessar `/register` e criar uma conta com usuário e senha simples,  
**para** começar a encurtar links imediatamente após o cadastro.

- **CA-09:** Ao acessar `/register`, o usuário vê o formulário de cadastro redesenhado (via `AuthShell` + `AuthForm` com `mode="register"`), com `autocomplete="new-password"` no campo Senha, sem campo "Confirmar senha", com indicação clara dos requisitos de usuário/senha e link `<NuxtLink to="/login">` para voltar ao login.
- **CA-10:** A validação inline do cadastro espelha exatamente as regras do backend (`User.cs` e `RegisterHandler.cs`):
  - Usuário obrigatório, entre 3 e 32 caracteres, aceitando apenas letras, números, `.`, `-` ou `_`.
  - Senha obrigatória, mínimo 6 caracteres, contendo pelo menos uma letra e um número.
  - Em caso de violação, o envio HTTP é bloqueado e o erro aparece inline no campo correspondente.
- **CA-11:** Ao submeter dados válidos, o frontend envia `POST /api/auth/register`, recebe `{ token, userId, username }`, autentica o usuário via `useAuth().setAuth(...)` e redireciona para `/`.
- **CA-12:** Quando o nome de usuário já existe (`400` do backend com `"Esse nome de usuário já está em uso."`), o erro é exibido de forma clara em `role="alert"` sem limpar o restante da tela.

---

## US-04 — Visibilidade de senha e acessibilidade
**Como** usuário digitando minha senha em desktop ou celular,  
**quero** poder alternar entre ocultar e mostrar a senha e navegar pelo teclado com foco visível,  
**para** evitar erros de digitação e usar o formulário com conforto e acessibilidade.

- **CA-13:** O campo de senha em `/login` e `/register` oferece um botão acessível (`type="button"`, `aria-pressed` e `aria-label` dinâmico `"Mostrar senha"` / `"Ocultar senha"`) que alterna o `type` do `<input>` entre `"password"` e `"text"`.
- **CA-14:** Todos os elementos interativos (inputs, botão mostrar/ocultar senha, botão principal, links de troca entre `/login` e `/register`) possuem foco por teclado bem definido via `:focus-visible` (sem outline nativo quebrado) e contraste mínimo WCAG AA.

---

## US-05 — Proteção de rotas e resiliência de rede
**Como** usuário navegando entre rotas autenticadas e públicas,  
**quero** ser redirecionado sem piscar de tela e receber mensagens claras caso o servidor ou proxy falhe,  
**para** ter uma experiência fluida e confiável.

- **CA-15:** Middlewares Nuxt protegem as rotas:
  - Visitante não autenticado acessando `/` é redirecionado para `/login` antes de renderizar o dashboard (`middleware/auth.ts`).
  - Usuário autenticado acessando `/login` ou `/register` é redirecionado para `/` antes de renderizar o formulário (`middleware/guest.ts`).
- **CA-16:** `useApi.ts` trata respostas HTTP com corpo vazio ou não-JSON (ex.: HTML 502/504/429 do Nginx) e falhas de rede sem lançar `SyntaxError`, retornando mensagem amigável ao usuário.
