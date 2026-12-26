import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

type RouteGuard = () => unknown;

async function loadMiddleware(path: string): Promise<RouteGuard> {
  const mod = await import(path);
  return mod.default as RouteGuard;
}

describe("route middlewares (TI-07)", () => {
  const isAuthenticatedRef = { value: false };
  const loadMock = vi.fn();
  const navigateToMock = vi.fn((path: string, options?: { replace?: boolean }) => ({ path, options }));
  beforeEach(() => {
    vi.resetModules();
    isAuthenticatedRef.value = false;
    loadMock.mockClear();
    navigateToMock.mockClear();
    vi.stubGlobal("defineNuxtRouteMiddleware", (handler: RouteGuard) => handler);
    vi.stubGlobal("useAuth", () => ({ isAuthenticated: isAuthenticatedRef, load: loadMock }));
    vi.stubGlobal("navigateTo", navigateToMock);
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it("auth middleware redirects unauthenticated visitors to /login with replace", async () => {
    const authMiddleware = await loadMiddleware("~/middleware/auth");
    isAuthenticatedRef.value = false;
    const result = authMiddleware();
    expect(loadMock).toHaveBeenCalledTimes(1);
    expect(navigateToMock).toHaveBeenCalledWith("/login", { replace: true });
    expect(result).toEqual({ path: "/login", options: { replace: true } });
  });

  it("auth middleware allows authenticated users without redirecting", async () => {
    const authMiddleware = await loadMiddleware("~/middleware/auth");
    isAuthenticatedRef.value = true;
    const result = authMiddleware();
    expect(loadMock).toHaveBeenCalledTimes(1);
    expect(navigateToMock).not.toHaveBeenCalled();
    expect(result).toBeUndefined();
  });

  it("guest middleware redirects authenticated users to / with replace", async () => {
    const guestMiddleware = await loadMiddleware("~/middleware/guest");
    isAuthenticatedRef.value = true;
    const result = guestMiddleware();
    expect(loadMock).toHaveBeenCalledTimes(1);
    expect(navigateToMock).toHaveBeenCalledWith("/", { replace: true });
    expect(result).toEqual({ path: "/", options: { replace: true } });
  });

  it("guest middleware allows unauthenticated visitors without redirecting", async () => {
    const guestMiddleware = await loadMiddleware("~/middleware/guest");
    isAuthenticatedRef.value = false;
    const result = guestMiddleware();
    expect(loadMock).toHaveBeenCalledTimes(1);
    expect(navigateToMock).not.toHaveBeenCalled();
    expect(result).toBeUndefined();
  });
});
