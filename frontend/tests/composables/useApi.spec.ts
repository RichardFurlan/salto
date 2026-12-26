import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useApi } from "~/composables/useApi";

function mockResponse(body: string, status: number, contentType = "application/json"): Response {
  return new Response(body, {
    status,
    headers: { "Content-Type": contentType }
  });
}

describe("useApi", () => {
  const tokenRef = { value: "jwt-token-123" as string | null };
  beforeEach(() => {
    tokenRef.value = "jwt-token-123";
    vi.stubGlobal("useAuth", () => ({ token: tokenRef }));
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("TU-05: parses JSON on 200, returns undefined on 204, and extracts ProblemDetails on 400/401", async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(mockResponse(JSON.stringify({ ok: true, id: "1" }), 200))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(mockResponse(JSON.stringify({ title: "Falha", detail: "Usuário já existe." }), 400))
      .mockResolvedValueOnce(mockResponse(JSON.stringify({ title: "Falha no login.", detail: "Credenciais inválidas." }), 401));
    vi.stubGlobal("fetch", fetchMock);
    const api = useApi();
    const okData = await api.request<{ ok: boolean; id: string }>("/api/test", { method: "POST", body: "{}" });
    expect(okData).toEqual({ ok: true, id: "1" });
    const sentInit = fetchMock.mock.calls[0][1] as RequestInit;
    const sentHeaders = sentInit.headers as Headers;
    expect(sentHeaders.get("Authorization")).toBe("Bearer jwt-token-123");
    expect(sentHeaders.get("Content-Type")).toBe("application/json");
    const emptyData = await api.request<void>("/api/links/abc", { method: "DELETE" });
    expect(emptyData).toBeUndefined();
    await expect(api.request("/api/auth/register")).rejects.toMatchObject({
      message: "Usuário já existe.",
      status: 400
    });
    await expect(api.request("/api/auth/login")).rejects.toMatchObject({
      message: "Credenciais inválidas.",
      status: 401
    });
  });

  it("TU-05: falls back to title or generic message when detail is absent and returns null on empty 200", async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(mockResponse("", 200))
      .mockResolvedValueOnce(mockResponse(JSON.stringify({ title: "Título do erro" }), 400))
      .mockResolvedValueOnce(mockResponse("erro simples", 500, "text/plain"));
    vi.stubGlobal("fetch", fetchMock);
    const api = useApi();
    expect(await api.request("/api/empty")).toBeNull();
    await expect(api.request("/api/title-only")).rejects.toMatchObject({
      message: "Título do erro",
      status: 400
    });
    await expect(api.request("/api/text-500")).rejects.toMatchObject({
      message: "Erro 500",
      status: 500
    });
  });

  it("TU-06: handles non-JSON gateway responses (502/503/504/429) without SyntaxError", async () => {
    const html = "<html><body>502 Bad Gateway</body></html>";
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(mockResponse(html, 502, "text/html"))
      .mockResolvedValueOnce(mockResponse(html, 503, "text/html"))
      .mockResolvedValueOnce(mockResponse(html, 504, "text/html"))
      .mockResolvedValueOnce(mockResponse("<html>429</html>", 429, "text/html"));
    vi.stubGlobal("fetch", fetchMock);
    const api = useApi();
    await expect(api.request("/api/links")).rejects.toMatchObject({
      message: "Serviço temporariamente indisponível. Tente novamente.",
      status: 502
    });
    await expect(api.request("/api/links")).rejects.toMatchObject({
      message: "Serviço temporariamente indisponível. Tente novamente.",
      status: 503
    });
    await expect(api.request("/api/links")).rejects.toMatchObject({
      message: "Serviço temporariamente indisponível. Tente novamente.",
      status: 504
    });
    await expect(api.request("/api/links")).rejects.toMatchObject({
      message: "Muitas tentativas. Aguarde um instante.",
      status: 429
    });
  });

  it("TU-06: rejects invalid non-JSON body on 200 and handles network errors gracefully", async () => {
    const fetchMock = vi.fn()
      .mockResolvedValueOnce(mockResponse("<html>not json</html>", 200, "text/html"))
      .mockRejectedValueOnce(new TypeError("Failed to fetch"));
    vi.stubGlobal("fetch", fetchMock);
    const api = useApi();
    await expect(api.request("/api/links")).rejects.toMatchObject({
      message: "Resposta inválida do servidor.",
      status: 200
    });
    await expect(api.request("/api/links")).rejects.toThrow(
      "Não foi possível conectar ao servidor. Verifique sua conexão."
    );
  });
});
