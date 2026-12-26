# ADR-002: Geração aleatória de código (estratégia A)

**Data:** 2026-12-05

## Contexto
O README propõe três estratégias: aleatória base62, sequence convertida para base62 e hash da URL.

## Decisão
Começar com **aleatória base62**, usando `RandomNumberGenerator` e até 8 tentativas em caso de colisão de chave primária. A colisão é detectada pela constraint do PostgreSQL e convertida em `false` pela porta `ILinkRepository.TryAddAsync`.

## Consequências
- Códigos imprevisíveis e não enumeráveis.
- Simples de implementar e testar.
- Em tabelas muito grandes, retries podem aumentar; o log registra quantas colisões ocorreram.
- Sequence e hash ficam como experimentos futuros, conforme o README.

## Evidência
`Domain/Links/LinkCode.cs`, `Application/Links/Commands/CreateLink/CreateLinkHandler.cs`, `Infrastructure/Postgres/LinkRepository.cs`.
