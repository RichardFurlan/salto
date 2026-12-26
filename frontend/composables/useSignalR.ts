import { HubConnectionBuilder, HubConnection, LogLevel, HttpTransportType } from '@microsoft/signalr';

export type LinkCreatedEvent = { requestId: string; code: string; longUrl: string; shortUrl: string; status: string; createdAt: string };
export type LinkFailedEvent = { requestId: string; longUrl: string; status: string; reason: string; failedAt: string };
export type LinkStatsEvent = { code: string; totalClicks: number; updatedAt: string };

export const useSignalR = () => {
  const auth = useAuth();
  const connection = useState<HubConnection | null>('sr_connection', () => null);
  const connected = useState<boolean>('sr_connected', () => false);

  const connect = async (handlers: {
    onCreated?: (e: LinkCreatedEvent) => void;
    onFailed?: (e: LinkFailedEvent) => void;
    onStats?: (e: LinkStatsEvent) => void;
  }) => {
    if (!process.client || !auth.token.value) return;
    if (connection.value) {
      await disconnect();
    }

    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/links', {
        accessTokenFactory: () => auth.token.value || '',
        transport: HttpTransportType.WebSockets | HttpTransportType.LongPolling
      })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    if (handlers.onCreated) conn.on('linkCreated', handlers.onCreated);
    if (handlers.onFailed) conn.on('linkCreationFailed', handlers.onFailed);
    if (handlers.onStats) conn.on('linkStatsUpdated', handlers.onStats);

    conn.onreconnected(() => { connected.value = true; });
    conn.onclose(() => { connected.value = false; });

    await conn.start();
    connection.value = conn;
    connected.value = true;
  };

  const disconnect = async () => {
    const conn = connection.value;
    connection.value = null;
    connected.value = false;
    if (conn) {
      try { await conn.stop(); } catch { /* ignore */ }
    }
  };

  return { connect, disconnect, connected };
};
