# ADR-005: Cache-aside no Redis

**Data:** 2026-12-05

## Contexto
O redirect é o caminho mais quente e não deve consultar o PostgreSQL em toda requisição.

## Decisão
Cache-aside com chave `link:{code}`:
- TTL de 24h para links ativos, limitado pelo tempo restante até `expires_at`.
- Jitter de ±10%.
- Cache negativo de 60s para códigos inexistentes.
- Invalidação com `DEL` ao desativar ou excluir.
- Se o Redis falhar, a aplicação cai para o PostgreSQL.

## Consequências
- Hit rate alto no caminho de leitura.
- Possível leitura desatualizada por até 60s em casos de status negativo.
- Sem Redis a API continua funcionando, com latência maior.

## Evidência
`Infrastructure/Redis/LinkCache.cs`, `Application/Links/Queries/Redirect/RedirectHandler.cs`, README seção 7.
