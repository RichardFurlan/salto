# ADR-009: PostgreSQL no host e Redis/RabbitMQ no Compose

**Data:** 2026-12-05

## Contexto
O PostgreSQL já estava instalado no PC e é usado como banco de estudo. Redis e RabbitMQ não precisavam ser instalados nativamente.

## Decisão
Manter o PostgreSQL como serviço do Windows, acessado pelo container da API via `host.docker.internal`. Redis e RabbitMQ rodam no Docker Compose com volumes e healthchecks.

## Consequências
- Dados do PostgreSQL ficam fora do ciclo de vida do Compose.
- É necessário liberar a rede do Docker no `pg_hba.conf` quando o PostgreSQL exige isso.
- Redis e RabbitMQ podem ser recriados sem reinstalação manual.

## Evidência
`.env`, `compose.yaml`, `README.md`.
