<template>
  <AuthShell
    title="Criar sua conta"
    subtitle="Escolha um usuário e uma senha para começar a encurtar links."
  >
    <AuthForm
      mode="register"
      :loading="loading"
      :server-error="serverError"
      @submit="handleRegister"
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
useHead({ title: "Criar conta · Salto" });

const auth = useAuth();
const api = useApi();
const loading = ref(false);
const serverError = ref("");

async function handleRegister(payload: { username: string; password: string }): Promise<void> {
  serverError.value = "";
  loading.value = true;
  try {
    const response = await api.request<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify(payload)
    });
    auth.setAuth(response);
    await navigateTo("/", { replace: true });
  } catch (error) {
    serverError.value = error instanceof Error ? error.message : "Não foi possível criar sua conta.";
  } finally {
    loading.value = false;
  }
}
</script>
