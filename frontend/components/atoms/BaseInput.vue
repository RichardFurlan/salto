<template>
  <div class="field">
    <label v-if="label" class="field__label" :for="inputId">{{ label }}</label>
    <div class="field__control">
      <input
        :id="inputId"
        v-model="model"
        class="field__input"
        :class="{ 'field__input--has-toggle': canTogglePassword }"
        :type="resolvedType"
        :placeholder="placeholder"
        :autocomplete="autocomplete"
        :disabled="disabled"
        :required="required"
        :aria-invalid="error ? 'true' : undefined"
        :aria-describedby="describedBy"
        @blur="$emit('blur', $event)"
      />
      <button
        v-if="canTogglePassword"
        type="button"
        class="field__toggle"
        :aria-pressed="passwordVisible"
        :aria-label="toggleLabel"
        :disabled="disabled"
        @click="togglePasswordVisibility"
      >
        <svg v-if="passwordVisible" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M10.733 5.076a10.744 10.744 0 0 1 11.205 6.575 1 1 0 0 1 0 .696 10.747 10.747 0 0 1-1.444 2.49" />
          <path d="M14.084 14.158a3 3 0 0 1-4.242-4.242" />
          <path d="M17.479 17.499a10.75 10.75 0 0 1-15.417-5.151 1 1 0 0 1 0-.696 10.75 10.75 0 0 1 4.446-5.143" />
          <path d="m2 2 20 20" />
        </svg>
        <svg v-else width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
          <path d="M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0" />
          <circle cx="12" cy="12" r="3" />
        </svg>
      </button>
    </div>
    <p v-if="error" :id="errorId" class="field__error">{{ error }}</p>
    <p v-else-if="hint" :id="hintId" class="field__hint">{{ hint }}</p>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, useId } from "vue";

interface BaseInputProps {
  id?: string;
  label?: string;
  type?: "text" | "password" | "url" | "email";
  placeholder?: string;
  hint?: string;
  error?: string;
  autocomplete?: string;
  disabled?: boolean;
  required?: boolean;
  showPasswordToggle?: boolean;
}

const model = defineModel<string>({ default: "" });

const props = withDefaults(defineProps<BaseInputProps>(), {
  id: undefined,
  label: undefined,
  type: "text",
  placeholder: "",
  hint: "",
  error: "",
  autocomplete: "off",
  disabled: false,
  required: false,
  showPasswordToggle: false
});

defineEmits<{
  blur: [event: FocusEvent];
}>();

const generatedId = useId();
const passwordVisible = ref(false);

const inputId = computed(() => props.id || generatedId);
const errorId = computed(() => `${inputId.value}-error`);
const hintId = computed(() => `${inputId.value}-hint`);
const canTogglePassword = computed(() => props.type === "password" && props.showPasswordToggle);
const resolvedType = computed(() => (canTogglePassword.value && passwordVisible.value ? "text" : props.type));
const toggleLabel = computed(() => (passwordVisible.value ? "Ocultar senha" : "Mostrar senha"));
const describedBy = computed(() => {
  if (props.error) {
    return errorId.value;
  }
  if (props.hint) {
    return hintId.value;
  }
  return undefined;
});

function togglePasswordVisibility(): void {
  passwordVisible.value = !passwordVisible.value;
}
</script>
