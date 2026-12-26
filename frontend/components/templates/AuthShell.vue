<template>
  <div class="auth-shell">
    <aside class="auth-aside" aria-label="Sobre o Salto">
      <div class="auth-brand">
        <div class="auth-brand__mark" aria-hidden="true">S</div>
        <div class="auth-brand__text">
          <span class="auth-brand__name">Salto</span>
          <span class="auth-brand__tag">Encurtador de links</span>
        </div>
      </div>
      <div class="auth-aside__body">
        <h2 class="auth-aside__title">Links curtos com criação assíncrona e status em tempo real.</h2>
        <ol class="auth-pipeline">
          <li class="auth-step">
            <span class="auth-step__code">POST /api/links → 202</span>
            <span class="auth-step__desc">Pedido entra na fila (links.create) como pendente.</span>
          </li>
          <li class="auth-step">
            <span class="auth-step__code">Worker → PostgreSQL</span>
            <span class="auth-step__desc">Validação idempotente e criação do código curto.</span>
          </li>
          <li class="auth-step">
            <span class="auth-step__code">SignalR → /hubs/links</span>
            <span class="auth-step__desc">Painel atualizado e cliques agregados via Redis.</span>
          </li>
        </ol>
      </div>
      <p class="auth-aside__footer">ASP.NET Core · RabbitMQ · Redis · PostgreSQL · Nuxt 3</p>
    </aside>
    <main class="auth-main">
      <div class="auth-panel">
        <p v-if="eyebrow" class="auth-eyebrow">{{ eyebrow }}</p>
        <h1 class="auth-title">{{ title }}</h1>
        <p class="auth-subtitle">{{ subtitle }}</p>
        <slot />
      </div>
    </main>
  </div>
</template>

<script setup lang="ts">
interface AuthShellProps {
  eyebrow?: string;
  title: string;
  subtitle: string;
}

withDefaults(defineProps<AuthShellProps>(), {
  eyebrow: undefined
});
</script>
