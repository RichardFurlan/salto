export type AuthUser = { userId: string; username: string; token: string };

const TOKEN_KEY = "salto_token";
const USER_KEY = "salto_user";

export const useAuth = () => {
  const user = useState<AuthUser | null>("auth_user", () => null);

  const load = () => {
    if (!process.client) return;
    const token = localStorage.getItem(TOKEN_KEY);
    const raw = localStorage.getItem(USER_KEY);
    if (token && raw) {
      try { user.value = JSON.parse(raw); } catch { clear(); }
    }
  };

  const setAuth = (payload: { token: string; userId: string; username: string }) => {
    const value: AuthUser = { token: payload.token, userId: payload.userId, username: payload.username };
    user.value = value;
    if (process.client) {
      localStorage.setItem(TOKEN_KEY, value.token);
      localStorage.setItem(USER_KEY, JSON.stringify(value));
    }
  };

  const clear = () => {
    user.value = null;
    if (process.client) {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
    }
  };

  const token = computed(() => user.value?.token ?? null);
  const isAuthenticated = computed(() => !!user.value?.token);

  return { user, token, isAuthenticated, load, setAuth, clear };
};
