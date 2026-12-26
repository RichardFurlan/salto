# ADR-003: RabbitMQ para eventos de clique

**Data:** 2026-12-05

## Contexto
O redirect não pode depender da gravação analítica do clique. O projeto também quer estudar uma ferramenta de mensageria dedicada.

## Decisão
Usar RabbitMQ com exchange `clicks` (direct), fila durável `clicks.write`, DLX `clicks.dlx` e DLQ `clicks.dead`. O worker consome em lote, confirma somente após o commit e usa `click_id` para idempotência.

## Consequências
- Redirect continua funcionando se o RabbitMQ cair; o clique é perdido (aceitável para analytics).
- Entrega at-least-once exige `ON CONFLICT (click_id) DO NOTHING` no worker.
- Mais uma peça de infraestrutura para operar e observar.

## Evidência
`Infrastructure/Messaging`, `backend/Salto.Worker`, README seção 8.
