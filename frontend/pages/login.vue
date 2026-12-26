<template>
  <AuthShell
    title="Entrar na sua conta"
    subtitle="Acompanhe seus links encurtados e cliques em tempo real."
  >
    <AuthForm
      mode="login"
      :loading="loading"
      :server-error="serverError"
      @submit="handleLogin"
    />
  </AuthShell>
</template>

<script setup lang="ts">
interface AuthResponse {
  token: string;
  userId: string;
  username: string;
}

definePageMeta({ middleware: "guest" });
useHead({ title: "Entrar · Salto" });

const auth = useAuth();
const api = useApi();
const loading = ref(false);
const serverError = ref("");

async function handleLogin(payload: { username: string; password: string }): Promise<void> {
  serverError.value = "";
  loading.value = true;
  try {
    const response = await api.request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify(payload)
    });
    auth.setAuth(response);
    await navigateTo("/", { replace: true });
  } catch (error) {
    serverError.value = error instanceof Error ? error.message : "Falha na autenticação.";
  } finally {
    loading.value = false;
  }
}
</script>
