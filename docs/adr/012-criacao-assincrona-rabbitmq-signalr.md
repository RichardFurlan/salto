# ADR-012: Criação de link assíncrona com RabbitMQ + confirmação em tempo real

**Data:** 2026-12-06

## Contexto
A criação de link era síncrona: a API validava, gravava no PostgreSQL e respondia `201` com o código. Em picos (muitas pessoas clicando ao mesmo tempo) ou com API/banco lentos, o cliente fica bloqueado esperando. O produto precisa aceitar a intenção rapidamente e concluir o processamento em background, como encurtadores de grande escala.

## Opções
- A) Manter síncrono (201) e escalar a API/banco.
- B) Aceitar pedido, enfileirar no RabbitMQ e processar no worker; confirmar via polling.
- C) Igual a B, mas confirmar via SignalR (tempo real) + endpoint de status.

## Decisão
Adotar **C**.
- `POST /api/links` valida o formato mínimo, grava `link_requests` como `Pending` (com `requestId`) e publica comando em `links.create`. Responde `202 Accepted`.
- `LinkCreationWorker` consome, valida regra de negócio, cria `links` + `link_stats` de forma **idempotente por `requestId`**, marca o pedido como `Completed/Failed` e publica resultado em `links.result`.
- API consome `links.result` e envia `linkCreated`/`linkCreationFailed` pelo hub SignalR `/hubs/links` (grupo por usuário).
- Contagem de cliques também publica `linkStatsUpdated` para atualizar o front.

## Consequências / trade-offs
- **Ganho:** API responde rápido sob pico; absorção de burst pelo RabbitMQ; melhor UX (pendente → ativo em tempo real).
- **Custo:** consistência eventual; contrato muda para `202`; precisa de idempotência, DLQ e observabilidade da fila.
- **Risco mitigado:** reentrega de mensagem não duplica link/pedido (idempotência por `requestId` + transação). Falhas de validação viram `Failed` com motivo.
- **Nota:** validação de negócio foi movida para o consumer (conforme requisito); a borda mantém validação mínima de payload.

## Evidência
- Código: `Api/Controllers/LinksController.cs`, `Application/Links/Commands/RequestLink/*`, `Worker/LinkCreationWorker.cs`, `Infrastructure/Messaging/*`, `Api/Hubs/LinksHub.cs`.
- Métrica esperada: comparar `202 aceitos` x registros em `link_requests/links` após drenar a fila (loadtest modo `create`).
