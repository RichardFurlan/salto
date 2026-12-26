# ADR-013: Autenticação simples com hash de senha + JWT

**Data:** 2026-12-06

## Contexto
O projeto usava `DemoUserId` fixo. Precisamos de login/cadastro simples para isolar links por usuário.

## Decisão
- Cadastro/Login com `username` + `senha` (mínimo 6, letras e números).
- Senha armazenada como hash PBKDF2-SHA256 com salt (100k iterações), comparação em tempo constante. **Senha nunca é criptografada com JWT**.
- JWT (HS256) usado apenas como token de autenticação da API e do SignalR.
- `user_id` dos links vem do claim do token.

## Consequências
- Simples e sem dependência externa de Identity.
- Para produção real: elevar custo (Argon2/bcrypt), política de segredo/rotação, refresh token e rate limit de login.
