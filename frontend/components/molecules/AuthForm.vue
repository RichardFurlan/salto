<template>
  <form class="auth-form" novalidate @submit.prevent="handleSubmit">
    <BaseInput
      v-model="username"
      label="Usuário"
      :placeholder="usernamePlaceholder"
      :hint="usernameHint"
      :error="fieldErrors.username"
      autocomplete="username"
      :disabled="loading"
      required
      @blur="handleFieldBlur('username')"
      @update:model-value="handleFieldInput('username')"
    />
    <BaseInput
      v-model="password"
      label="Senha"
      type="password"
      :placeholder="passwordPlaceholder"
      :hint="passwordHint"
      :error="fieldErrors.password"
      :autocomplete="passwordAutocomplete"
      :disabled="loading"
      required
      show-password-toggle
      @blur="handleFieldBlur('password')"
      @update:model-value="handleFieldInput('password')"
    />
    <div v-if="serverError" class="auth-alert" role="alert" aria-live="polite">
      <svg class="auth-alert__icon" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
        <circle cx="12" cy="12" r="10" />
        <line x1="12" x2="12" y1="8" y2="12" />
        <line x1="12" x2="12.01" y1="16" y2="16" />
      </svg>
      <span>{{ serverError }}</span>
    </div>
    <BaseButton class="auth-form__submit" type="submit" :loading="loading" block>
      {{ submitLabel }}
    </BaseButton>
    <p class="auth-switch">
      {{ switchPrompt }}
      <NuxtLink class="auth-switch__link" :to="switchRoute">{{ switchLinkLabel }}</NuxtLink>
    </p>
  </form>
</template>

<script setup lang="ts">
import { computed, reactive, ref } from "vue";
import { normalizeUsername, validateAuthForm, validatePassword, validateUsername } from "~/utils/authValidation";

interface AuthFormProps {
  mode: "login" | "register";
  loading?: boolean;
  serverError?: string;
}

const props = withDefaults(defineProps<AuthFormProps>(), {
  loading: false,
  serverError: ""
});

const emit = defineEmits<{
  submit: [payload: { username: string; password: string }];
}>();

const username = ref("");
const password = ref("");
const touched = reactive({ username: false, password: false });
const fieldErrors = reactive<{ username?: string; password?: string }>({});

const isRegister = computed(() => props.mode === "register");
const usernamePlaceholder = computed(() => (isRegister.value ? "ex: ana.silva" : "seu.usuario"));
const usernameHint = computed(() => (isRegister.value ? "3 a 32 caracteres: letras, números, ponto, hífen ou _." : ""));
const passwordPlaceholder = computed(() => (isRegister.value ? "Mínimo de 6 caracteres" : "Digite sua senha"));
const passwordHint = computed(() => (isRegister.value ? "Use ao menos 6 caracteres combinando letras e números." : ""));
const passwordAutocomplete = computed(() => (isRegister.value ? "new-password" : "current-password"));
const submitLabel = computed(() => {
  if (props.loading) {
    return isRegister.value ? "Criando conta..." : "Entrando...";
  }
  return isRegister.value ? "Criar conta" : "Entrar";
});
const switchPrompt = computed(() => (isRegister.value ? "Já tem conta?" : "Não tem conta?"));
const switchLinkLabel = computed(() => (isRegister.value ? "Entrar" : "Criar conta"));
const switchRoute = computed(() => (isRegister.value ? "/login" : "/register"));

function validateSingleField(field: "username" | "password"): void {
  if (field === "username") {
    fieldErrors.username = validateUsername(username.value, props.mode);
    return;
  }
  fieldErrors.password = validatePassword(password.value, props.mode);
}

function handleFieldBlur(field: "username" | "password"): void {
  touched[field] = true;
  validateSingleField(field);
}

function handleFieldInput(field: "username" | "password"): void {
  if (touched[field] || fieldErrors[field]) {
    validateSingleField(field);
  }
}

function handleSubmit(): void {
  touched.username = true;
  touched.password = true;
  const errors = validateAuthForm({ username: username.value, password: password.value }, props.mode);
  fieldErrors.username = errors.username;
  fieldErrors.password = errors.password;
  if (errors.username || errors.password) {
    return;
  }
  emit("submit", { username: normalizeUsername(username.value), password: password.value });
}
</script>
