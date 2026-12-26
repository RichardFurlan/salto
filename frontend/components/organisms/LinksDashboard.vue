<template>
  <section class="card">
    <div class="section-head">
      <div>
        <p class="eyebrow">Seus links</p>
        <h2 class="section-title">Links recentes</h2>
      </div>
      <div class="section-head__meta">
        <StatusBadge :tone="connected ? 'ok' : 'warn'">{{ connected ? 'tempo real' : 'offline' }}</StatusBadge>
        <button class="link-action" type="button" @click="$emit('refresh')">Atualizar</button>
      </div>
    </div>

    <p v-if="loading" class="muted">Carregando links...</p>
    <p v-else-if="error" class="form-error">{{ error }}</p>
    <p v-else-if="links.length === 0" class="empty">Nenhum link ainda. Crie o primeiro acima.</p>

    <div v-else class="links-list">
      <LinkCard v-for="item in links" :key="item.code || item.requestId" :link="item" @toggle="$emit('toggle', $event)" @remove="$emit('remove', $event)" />
    </div>
  </section>
</template>
<script setup lang="ts">
import type { LinkItem } from '~/components/molecules/LinkCard.vue';
defineProps<{ links: LinkItem[]; loading?: boolean; error?: string; connected?: boolean }>();
defineEmits<{ refresh: []; toggle: [link: LinkItem]; remove: [link: LinkItem] }>();
</script>
