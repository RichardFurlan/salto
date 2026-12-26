# Contratos Públicos & Interfaces (DX) — `dashboard-redesign-and-hardening`

> Este contrato permite que `frontend` e `backend` avancem em paralelo usando exatamente os mesmos DTOs, rotas, eventos SignalR e props de componentes.

---

## 1. Contratos HTTP (Backend API)

### 1.1 `GET /api/links/requests` *(Novo)*
Retorna solicitações recentes do usuário autenticado que ainda estão `pending` ou terminaram em `failed` (ordenadas por `createdAt DESC`).

- **Auth:** `Authorization: Bearer <JWT>` (obrigatório; `401` se ausente/inválido).
- **Query params opcionais:** `limit` (`int`, default `20`, clamp `1..50`).
- **Response `200 OK`:**
```json
{
  "items": [
    {
      "requestId": "7f5d2a1b-8c4e-4b9a-a2d1-1e2f3a4b5c6d",
      "status": "pending",
      "code": null,
      "shortUrl": null,
      "longUrl": "https://exemplo.com/artigo",
      "error": null,
      "createdAt": "2026-12-26T18:50:00Z"
    }
  ]
}
```
- **DTO C# (`Salto.Api/Application/Links/Common/LinkDtos.cs`):**
  - Estender `LinkRequestStatusResponse` com `DateTimeOffset CreatedAt` (retrocompatível para consumidores JSON existentes que ignoram campos adicionais) ou criar `LinkRequestListResponse(IReadOnlyList<LinkRequestStatusResponse> Items)`.
  - `status` serializado em lowercase: `"pending" | "failed"`.

### 1.2 `POST /api/links` *(Contrato externo preservado; tipagem interna endurecida)*
- **Request:** `{ "longUrl": string }`
- **Responses:**
  - `202 Accepted`: `{ "requestId": string, "status": "pending", "longUrl": string }`
  - `400 Bad Request` (`ProblemDetails`): quando `RequestLinkErrorKind.Validation` (URL vazia ou `> 2048` chars).
  - `503 Service Unavailable` (`ProblemDetails`): quando `RequestLinkErrorKind.QueueUnavailable` (falha ao publicar no RabbitMQ).
- **Tipo interno (`RequestLinkCreationHandler.cs`):**
```csharp
public enum RequestLinkErrorKind { None, Validation, QueueUnavailable }
public sealed record RequestLinkResult(bool Accepted, Guid? RequestId, string? Status, string? Error, RequestLinkErrorKind ErrorKind = RequestLinkErrorKind.None);
```

### 1.3 `GET /api/links` *(Preservado)*
- **Response `200 OK`:** `{ "items": LinkResponse[] }`
```ts
export type LinkResponse = {
  code: string;
  shortUrl: string;
  longUrl: string;
  status: 'active' | 'inactive' | 'expired' | string;
  isActive: boolean;
  createdAt: string;
  expiresAt: string;
  totalClicks: number;
};
```

### 1.4 `GET /api/links/{code}/clicks` *(Já existente, agora consumido pela UI)*
- **Query params:** `before?: string` (ISO-8601), `limit?: number` (default 20, max 100).
- **Response `200 OK`:**
```ts
export type ClickResponse = {
  clickId: string;
  clickedAt: string;
  referrer: string | null;
  userAgent: string | null;
  country: string | null;
};

export type ClickListResponse = {
  items: ClickResponse[];
  nextBefore: string | null;
};
```

---

## 2. Contratos SignalR (`/hubs/links`)

Eventos existentes preservados:
- `linkCreated`: `{ requestId, code, longUrl, shortUrl, status: "active", createdAt }`
- `linkCreationFailed`: `{ requestId, longUrl, status: "failed", reason, failedAt }`
- `linkStatsUpdated`: `{ code, totalClicks, updatedAt }`

### Composable `useSignalR` (`frontend/composables/useSignalR.ts`)
```ts
export type SignalRStatus = 'disconnected' | 'connecting' | 'connected' | 'reconnecting';

export type SignalRHandlers = {
  onCreated?: (e: LinkCreatedEvent) => void;
  onFailed?: (e: LinkFailedEvent) => void;
  onStats?: (e: LinkStatsEvent) => void;
  onReconnected?: () => void;
};

// Retorno público:
// { connect, disconnect, connected: ComputedRef<boolean>, status: Ref<SignalRStatus> }
```
- `connect()` nunca deve lançar unhandled rejection em falha de handshake: registra status `'disconnected'` e retorna `false` (ou `true` se conectado), mantendo a UI funcional com botão `Atualizar`.

---

## 3. Contratos de Componentes Frontend

### 3.1 `AppShell.vue`
- **Props:** `{ username?: string; realtimeStatus?: SignalRStatus }`
- **Emits:** `{ logout: [] }`
- **Slots:** `default`

### 3.2 `LinkCreateForm.vue`
- **Props:** nenhum obrigatório.
- **Emits:** `{ created: [payload: { requestId: string; longUrl: string }] }`
- **Comportamento:** valida apenas `url.trim().length > 0` no cliente (exibindo erro inline via `BaseInput :error`), envia `POST /api/links`, usa `BaseButton :loading="loading"`.

### 3.3 `LinksDashboard.vue`
- **Props:**
```ts
{
  links: LinkItem[];
  loading?: boolean;
  error?: string;
  realtimeStatus?: SignalRStatus;
  busyCodes?: Record<string, boolean>;
}
```
- **Emits:**
```ts
{
  refresh: [];
  toggle: [link: LinkItem];
  remove: [link: LinkItem];
  inspectClicks: [link: LinkItem];
}
```
- Gerencia internamente `searchQuery` e `statusFilter` (`'all' | 'active' | 'pending' | 'inactive' | 'expired' | 'failed'`) para filtragem instantânea em memória.

### 3.4 `LinkCard.vue`
- **Tipo `LinkItem`:**
```ts
export type LinkItem = {
  requestId?: string;
  code?: string;
  shortUrl?: string;
  longUrl: string;
  status: string;
  isActive?: boolean;
  createdAt?: string;
  expiresAt?: string;
  totalClicks?: number;
  pending?: boolean;
  error?: string;
};
```
- **Props:** `{ link: LinkItem; busy?: boolean }`
- **Emits:** `{ toggle: [link: LinkItem]; remove: [link: LinkItem]; inspectClicks: [link: LinkItem] }`

### 3.5 `LinkClicksDrawer.vue` *(Novo)*
- **Props:** `{ open: boolean; link: LinkItem | null }`
- **Emits:** `{ close: [] }`
- Busca `GET /api/links/${code}/clicks` ao abrir/trocar `link.code`; suporta `Carregar mais` usando `nextBefore`, fechamento via botão `Fechar`, backdrop ou tecla `Escape`.

### 3.6 `ConfirmDialog.vue` *(Novo)*
- **Props:** `{ open: boolean; title: string; message: string; confirmLabel?: string; cancelLabel?: string; loading?: boolean; danger?: boolean }`
- **Emits:** `{ confirm: []; cancel: [] }`
- Acessível: `role="dialog"`, `aria-modal="true"`, `aria-labelledby`, fecha no `Escape` quando `!loading`.

### 3.7 `StatusBadge.vue`
- **Props:** `{ tone?: 'ok' | 'warn' | 'bad' | 'neutral' }` (preservado, com contraste WCAG 2.1 AA revisado).
