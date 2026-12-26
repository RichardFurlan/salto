# ADR-001: Código curto com 7 caracteres base62

**Data:** 2026-12-05

## Contexto
O produto precisa de códigos curtos, legíveis em URL e com espaço suficiente para crescer sem colisões frequentes.

## Opções
- 5 caracteres base62: 916 milhões de combinações.
- 6 caracteres base62: 56,8 bilhões.
- 7 caracteres base62: 3,52 trilhões.
- Códigos sequenciais: previsíveis e enumeráveis.

## Decisão
Usar exatamente 7 caracteres de `[0-9A-Za-z]` (base62). A regra é garantida no domínio (`LinkCode`) e também por `CHECK` no PostgreSQL.

## Consequências
- Espaço de 62⁷ ≈ 3,52 trilhões de códigos.
- URL curta com 7 caracteres, adequada ao estudo.
- O banco impõe o formato, evitando dados inválidos por outros caminhos.

## Evidência
README seção 4; migration `InitialCreate` com `chk_code_format`.
