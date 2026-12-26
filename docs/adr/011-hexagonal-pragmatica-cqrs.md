# ADR-011: Hexagonal pragmática com CQRS

**Data:** 2026-12-05

## Contexto
O projeto é pequeno, mas precisa separar regras de negócio, casos de uso e detalhes de infraestrutura sem a cerimônia de uma Clean Architecture completa.

## Decisão
Organizar o backend em:
- **Domain**: entidades `Link`, `LinkStats`, `Click` e value objects (`LinkCode`, `DestinationUrl`). Setters privados e comportamento no próprio domínio.
- **Application**: comandos, queries e handlers. As portas (`ILinkRepository`, `ILinkCache`, `IClickEventPublisher`) ficam na aplicação. Os casos de uso orquestram banco, cache e mensageria.
- **Infrastructure**: adapters EF Core/PostgreSQL, Redis e RabbitMQ.
- **Api**: controllers, Swagger e composição de DI.

CQRS é explícito na separação de pastas `Commands` e `Queries`, sem MediatR. Não há benefício em introduzir um mediator para este tamanho de projeto.

## Consequências
- Domínio não referencia EF Core, Npgsql, Redis ou RabbitMQ.
- Casos de uso podem ser testados com dublês das portas.
- Menos camadas e mapeamentos do que uma Clean Architecture completa.
- A composição de DI fica concentrada em `Program.cs`.

## Evidência
Estrutura `backend/Salto.Api/{Domain,Application,Infrastructure,Api}`.
