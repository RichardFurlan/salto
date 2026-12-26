# ADR-004: Redirect 302

**Data:** 2026-12-05

## Contexto
301 permite cache no navegador e reduz a carga, mas também reduz a contagem de cliques. 302 mantém o Salto no caminho de cada acesso.

## Decisão
Responder `302 Found` no caminho crítico. O objetivo inicial é medir todos os cliques e comparar o comportamento antes/depois do cache.

## Consequências
- Cada acesso passa pelo Salto e pode gerar evento de clique.
- Mais carga no redirect em comparação com 301.
- O experimento com 301 continua documentado no README.

## Evidência
`Api/Controllers/RedirectController.cs` e `Application/Links/Queries/Redirect/RedirectHandler.cs`.
