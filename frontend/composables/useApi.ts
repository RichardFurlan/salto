type ApiErrorBody = { title?: string; detail?: string; status?: number };

export type HttpError = Error & { status?: number };

function createHttpError(message: string, status: number): HttpError {
  const error = new Error(message) as HttpError;
  error.status = status;
  return error;
}

function tryParseJson(text: string): { ok: true; data: unknown } | { ok: false } {
  try {
    return { ok: true, data: JSON.parse(text) };
  } catch {
    return { ok: false };
  }
}

function getFallbackHttpMessage(status: number): string {
  if (status === 502 || status === 503 || status === 504) {
    return "Serviço temporariamente indisponível. Tente novamente.";
  }
  if (status === 429) {
    return "Muitas tentativas. Aguarde um instante.";
  }
  return `Erro ${status}`;
}

export const useApi = () => {
  const auth = useAuth();
  const request = async <T>(path: string, init: RequestInit = {}): Promise<T> => {
    const headers = new Headers(init.headers || {});
    if (!headers.has("Content-Type") && init.body) headers.set("Content-Type", "application/json");
    if (auth.token.value) headers.set("Authorization", `Bearer ${auth.token.value}`);
    let response: Response;
    try {
      response = await fetch(path, { ...init, headers });
    } catch {
      throw new Error("Não foi possível conectar ao servidor. Verifique sua conexão.");
    }
    if (response.status === 204) return undefined as T;
    const text = await response.text();
    const parsed = text ? tryParseJson(text) : { ok: true as const, data: null };
    if (!response.ok) {
      const errorBody = parsed.ok && parsed.data && typeof parsed.data === "object"
        ? (parsed.data as ApiErrorBody)
        : undefined;
      const message = errorBody?.detail || errorBody?.title || getFallbackHttpMessage(response.status);
      throw createHttpError(message, response.status);
    }
    if (!parsed.ok) {
      throw createHttpError("Resposta inválida do servidor.", response.status);
    }
    return parsed.data as T;
  };
  return { request };
};
