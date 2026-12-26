<template>
  <button
    class="btn"
    :class="[`btn--${variant}`, { 'btn--block': block, 'btn--loading': loading }]"
    :disabled="isDisabled"
    :aria-busy="loading ? 'true' : undefined"
    :type="type"
  >
    <span v-if="loading" class="btn__spinner" aria-hidden="true" />
    <slot />
  </button>
</template>

<script setup lang="ts">
import { computed } from "vue";

interface BaseButtonProps {
  variant?: "primary" | "ghost" | "danger";
  block?: boolean;
  disabled?: boolean;
  loading?: boolean;
  type?: "button" | "submit" | "reset";
}

const props = withDefaults(defineProps<BaseButtonProps>(), {
  variant: "primary",
  block: false,
  disabled: false,
  loading: false,
  type: "button"
});

const isDisabled = computed(() => props.disabled || props.loading);
</script>
