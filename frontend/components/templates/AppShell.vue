<template>
  <div class="page">
    <header class="topbar">
      <div class="brand">
        <div class="brand__mark">S</div>
        <div>
          <p class="brand__name">Salto</p>
          <p class="brand__tag">encurtador de links</p>
        </div>
      </div>

      <div class="topbar__right">
        <span class="muted small" v-if="username">Olá, <strong>{{ username }}</strong></span>
        <BaseButton variant="ghost" @click="$emit('logout')">Sair</BaseButton>
      </div>
    </header>
    <main class="container">
      <slot />
    </main>
  </div>
</template>
<script setup lang="ts">
defineProps<{ username?: string }>();
defineEmits<{ logout: [] }>();
</script>
