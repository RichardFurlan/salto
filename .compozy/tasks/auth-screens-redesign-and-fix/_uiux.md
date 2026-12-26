# Especificação de UI/UX — Redesign das Telas de Autenticação

**Spec:** [\_spec.md](file:///C:/Projetos/EncurtadorLink/.compozy/tasks/auth-screens-redesign-and-fix/_spec.md)  
**Skill obrigatória:** `impeccable` (fluxo de **Redesign completo**: `init` → `PRODUCT.md` + `DESIGN.md` → `new-work` → `reference/craft-floor.md` + verificação visual)

---

## 1. Modo de Superfície e Direção Visual
- **Modo `impeccable`:** **Operate** com assinatura editorial/técnica de produto de infraestrutura (o usuário está entrando em uma ferramenta real de encurtamento assíncrono com telemetria em tempo real — clareza, precisão, velocidade e confiança vêm antes de ornamento).
- **Redesign completo (não polish incremental):**
  - Tratar os prints antigos como **anti-referência** (card branco solto num fundo cinza-azulado genérico, sem hierarquia nem presença de produto).
  - Documentar a identidade e os tokens em `PRODUCT.md` e `DESIGN.md` na raiz do repositório antes de implementar os estilos.
  - **Restrição de compatibilidade:** manter no `main.css` as classes/variáveis necessárias para que o Dashboard (`pages/index.vue`) continue íntegro e legível, enquanto o universo visual das telas de autenticação (`/login` e `/register`) vive no novo `AuthShell.vue` + tokens definidos em `DESIGN.md`.

---

## 2. Estrutura das Telas (`/login` e `/register`)

### Desktop (`>= 960px`)
- Layout dividido (split-screen assimétrico) ou composição arquitetônica limpa que ocupa `100dvh` sem scroll desnecessário:
  - **Lado de contexto/marca (Salto):** marca Salto, proposta de valor objetiva e factual do produto (encurtamento assíncrono via fila + atualização em tempo real + métricas de cliques — sem promessas inventadas nem números falsos).
  - **Lado do formulário:** superfície dedicada contendo cabeçalho claro (`title` + `subtitle`), `AuthForm` com campos bem espaçados, botão primário full-width e link de navegação entre `/login` e `/register`.

### Tablet e Mobile (`< 960px`, testado em `375x812`)
- Coluna única priorizando o formulário acima da dobra (o painel lateral decorativo/contexto recolhe para um cabeçalho compacto da marca Salto, garantindo que título, campos e botão principal fiquem imediatamente acessíveis sem rolagem excessiva).
- Alvos de toque ≥ `44px` de altura para inputs, botão de mostrar/ocultar senha, botão de submit e link de navegação.
- Zero overflow horizontal (`scrollWidth <= clientWidth`).

---

## 3. Copy e Conteúdo por Tela

| Elemento | `/login` | `/register` |
|---|---|---|
| Título (`h1`) | `Entrar na sua conta` | `Criar sua conta` |
| Subtítulo | `Acompanhe seus links encurtados e cliques em tempo real.` | `Escolha um usuário e uma senha para começar a encurtar links.` |
| Label Usuário | `Usuário` | `Usuário` |
| Placeholder Usuário | `seu.usuario` | `ex: ana.silva` |
| Hint Usuário | *(nenhum)* | `3 a 32 caracteres: letras, números, ponto, hífen ou _.` |
| Label Senha | `Senha` | `Senha` |
| Placeholder Senha | `Digite sua senha` | `Mínimo de 6 caracteres` |
| Hint Senha | *(nenhum)* | `Use ao menos 6 caracteres combinando letras e números.` |
| Botão principal | `Entrar` (`Entrando...` em loading) | `Criar conta` (`Criando conta...` em loading) |
| Link secundário | `Não tem conta? Criar conta` → `/register` | `Já tem conta? Entrar` → `/login` |

---

## 4. Matriz de Estados Obrigatórios

| Estado | Comportamento Visual e Semântico |
|---|---|
| **Inicial (vazio)** | Campos limpos, foco não forçado de forma abrupta que esconda labels, botão principal habilitado e legível. |
| **Foco por teclado (`:focus-visible`)** | Anel de foco customizado com alto contraste e offset limpo em inputs, botão de senha, botão principal e `<NuxtLink>`. Nunca depender de outline preto padrão sem estilização. |
| **Erro de validação por campo** | Borda e texto de erro em cor semântica de erro abaixo do campo específico; `aria-invalid="true"` e `aria-describedby` apontando para a mensagem; desaparece assim que o usuário corrige o campo. |
| **Erro de API / Rede** | Banner de alerta com `role="alert"` e `aria-live="polite"` acima do botão principal, com contraste WCAG AA, exibindo `detail` do backend ou fallback legível. |
| **Loading (submit em andamento)** | Botão principal com spinner/indicador sutil + label de progresso (`Entrando...` / `Criando conta...`), `disabled` + `aria-busy="true"`; inputs desabilitados para evitar alteração durante a chamada. |
| **Toggle mostrar/ocultar senha** | Ícone SVG claro (olho aberto/fechado) dentro do wrapper do input sem sobrepor o texto digitado (`padding-right` adequado), `aria-pressed` e `aria-label` atualizados dinamicamente. |
| **Sucesso** | Redirecionamento imediato para `/` sem flash de erro. |

---

## 5. Checklist de Acessibilidade e Craft (`craft-floor.md`)
- Hierarquia semântica correta: único `<h1>` por página, `<main>`, `<form novalidate>` (para validação inline controlada em vez de tooltips nativos inconsistentes), `<label :for="inputId">`.
- Contraste mínimo `4.5:1` para texto normal e `3:1` para texto grande/bordas de input/ícones interativos.
- Respeitar `@media (prefers-reduced-motion: reduce)` em transições/animações.
- `autocomplete="username"` e `autocomplete="current-password"` (`/login`) / `autocomplete="new-password"` (`/register`) para compatibilidade total com gerenciadores de senha.
