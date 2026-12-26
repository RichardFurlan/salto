# ADR-010: Swagger/OpenAPI no backend

**Data:** 2026-12-05

## Contexto
Durante o estudo é útil inspecionar e executar os endpoints sem montar requisições manualmente.

## Decisão
Usar Swashbuckle com Swagger UI em `/swagger` e contrato em `/swagger/v1/swagger.json`. Os controllers têm comentários XML que alimentam a documentação. O Nginx encaminha `/swagger` para a API.

## Consequências
- Contrato sempre próximo do código.
- Documentação inclui códigos de resposta esperados.
- Em produção real, o Swagger deveria ser protegido ou desabilitado; neste ambiente local ele fica habilitado.

## Evidência
`backend/Salto.Api/Program.cs`, `Api/Controllers`, `infra/nginx/default.conf`.
