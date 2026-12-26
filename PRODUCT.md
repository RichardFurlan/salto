# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

Desenvolvedores, engenheiros e estudantes de arquitetura de software que utilizam o **Salto** em ambiente local ou de laboratório para encurtar URLs e observar na prática um fluxo assíncrono com fila, cache, persistência relacional e atualização em tempo real.

- **Visitante não autenticado:** acessa `/` (redirecionado para `/login`), `/login` ou `/register`, cria uma conta com usuário e senha ou entra em uma conta existente para acessar seus próprios links.
- **Usuário autenticado:** cria links encurtados, acompanha transições de status (`pending` → `active`/`failed`) em tempo real e consulta/gerencia cliques agregados no painel `/`.

## Product Purpose

O **Salto** é um encurtador de links criado para estudo de arquitetura (CQRS, cache-aside, mensageria, concorrência e atualização em tempo real). O sucesso do produto é entregar uma experiência web funcional, direta e confiável sobre uma arquitetura distribuída real: a criação de um link retorna `202 Accepted` imediatamente enquanto um worker valida e persiste o registro, e o navegador reflete o resultado sem recarregar a página.

## Positioning

Diferente de encurtadores síncronos simples que apenas gravam no banco e respondem `200`, o Salto separa explicitamente intenção de persistência e efeito real no fluxo de trabalho visível ao usuário:

1. **Criação assíncrona:** `POST /api/links` cria `link_requests` com status `Pending`, publica `links.create` no RabbitMQ e retorna `202 { requestId }`.
2. **Processamento em worker:** `LinkCreationWorker` consome `links.create`, valida URL/regras, persiste `links` + `link_stats` de forma idempotente por `requestId` e publica em `links.result`.
3. **Tempo real:** `LinkResultConsumerService` consome `links.result` e notifica o grupo do usuário via SignalR (`/hubs/links`) com `linkCreated` ou `linkCreationFailed`.
4. **Redirect e telemetria em lote:** `GET /{code}` faz cache-aside no Redis com fallback no PostgreSQL, responde `302` e publica evento `clicks` (best-effort); o worker agrega em lote, atualiza `link_stats` e envia `linkStatsUpdated`.

## Operating Context

- **Aplicação web:** SPA estática Nuxt 3 (`ssr: false`, `nitro.preset: "static"`) servida por Nginx em `http://localhost:8080` (Docker Compose).
- **Backend:** ASP.NET Core `net9.0` (API + Worker `BackgroundService`), PostgreSQL (local/host), Redis e RabbitMQ.
- **Testes de carga:** CLI em Go (`loadtest/cmd/loadtest`) exercitando criação assíncrona autenticada por JWT e redirects/cliques.
- **Fluxo de entrada:** rotas dedicadas `/login` e `/register` protegidas pelo middleware `guest`, e painel `/` protegido pelo middleware `auth`.
- **Regras de negócio reais de autenticação (`User.cs` / `RegisterHandler.cs`):**
  - Usuário normalizado com `trim().toLowerCase()`; no cadastro, 3 a 32 caracteres (`[a-z0-9._-]`).
  - Senha obrigatória; no cadastro, mínimo de 6 caracteres contendo pelo menos uma letra e um número. Sem campo "Confirmar senha".
  - Endpoints existentes: `POST /api/auth/login`, `POST /api/auth/register`, `GET /api/auth/me`.

## Capabilities and Constraints

- **Autenticação e segurança:** senhas armazenadas com hash PBKDF2-SHA256 com salt no backend; sessão no frontend/API/SignalR via JWT (`Authorization: Bearer` e query `access_token` no hub). Cada usuário é dono dos próprios links (`user_id` do token).
- **Escopo atual (auth):** não existem recuperação de senha ("Esqueci minha senha"), OAuth/login social, MFA nem confirmação de senha no cadastro. Não exibir links ou controles para recursos inexistentes.
- **Roteamento Nginx:** `infra/nginx/default.conf` usa fallback SPA `try_files $uri $uri/ /index.html;` e regex de redirect curto `^/[0-9A-Za-z]{7}$` (exatamente 7 caracteres). Rotas de autenticação (`/login` com 5 chars, `/register` com 8 chars) não colidem com o regex.
- **Compatibilidade técnica:** o frontend usa Atomic Design em `frontend/components/atoms|molecules|organisms|templates`. Componentes e classes globais do painel (`pages/index.vue`) devem permanecer íntegros e compatíveis.
- **Idioma da interface:** português do Brasil (`lang="pt-BR"`).

## Brand Commitments

- **Nome:** Salto
- **Identidade existente:** marca com monograma `S` em azul cobalto (`#2457d6`), tipografia `DM Sans` + `Fraunces` já configurada no `frontend/nuxt.config.ts`.
- **Tom de voz:** técnico, direto, factual e sem marketing exagerado. Explica o que acontece na arquitetura sem inventar promessas, estatísticas ou jargão vazio.

## Evidence on Hand

- `AGENTS.md` — documentação real da arquitetura, fluxos assíncronos, segurança e execução.
- `frontend/nuxt.config.ts`, `frontend/assets/css/main.css` e componentes em `frontend/components/` — código-fonte atual da interface.
- `infra/nginx/default.conf` — regras reais de proxy e fallback SPA.
- **Ausências que NÃO devem ser fabricadas:** não existem depoimentos de clientes, logotipos de terceiros, SLA/uptime, benchmarks oficiais de latência, planos de preço ou métricas de adoção.

## Product Principles

1. **Verdade arquitetural acima de ornamento:** toda explicação na interface descreve apenas o que o sistema realmente faz (fila, worker, cache, tempo real).
2. **Feedback imediato e explícito:** erros de validação, falhas HTTP/proxy e estados pendentes/ativos/em carregamento são sempre visíveis e acionáveis.
3. **Atrito mínimo na entrada:** login e cadastro diretos em rotas dedicadas, sem campos desnecessários e com compatibilidade total com gerenciadores de senha.
4. **Resiliência e compatibilidade:** proteger rotas antes da renderização para evitar flashes, tratar respostas não-JSON e preservar o painel autenticado existente.

## Accessibility & Inclusion

- Conformidade mínima **WCAG 2.1 AA**: contraste `>= 4.5:1` para texto normal e placeholders, `>= 3:1` para texto grande, bordas de input, anéis de foco e ícones interativos.
- Navegação completa por teclado com indicador `:focus-visible` de alto contraste.
- Formulários semânticos (`<main>`, único `<h1>`, `<form novalidate>`, `<label for>`, `aria-invalid`, `aria-describedby`, `role="alert"` / `aria-live="polite"` para erros da API, `aria-busy="true"` em loading).
- Alvos de toque com altura mínima de `44px` em mobile e respeito a `@media (prefers-reduced-motion: reduce)`.
