export default defineNuxtRouteMiddleware(() => {
  const auth = useAuth();
  auth.load();
  if (!auth.isAuthenticated.value) {
    return navigateTo("/login", { replace: true });
  }
});
