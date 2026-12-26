<template>
  <article class="link-card" :class="{ 'link-card--pending': link.pending }">
    <div class="link-card__main">
      <div class="link-card__top">
        <StatusBadge :tone="tone">{{ statusLabel }}</StatusBadge>
        <span class="muted small">{{ formatDate(link.createdAt) }}</span>
      </div>

      <div class="link-card__url">
        <template v-if="link.shortUrl">
          <a class="short-url" :href="link.shortUrl" target="_blank" rel="noreferrer">{{ link.shortUrl }}</a>
          <button class="copy-btn" type="button" @click="copy" :disabled="!link.shortUrl">{{ copied ? 'Copiado' : 'Copiar' }}</button>
        </template>
        <template v-else>
          <span class="short-url short-url--pending">gerando código...</span>
        </template>
      </div>

      <p class="long-url" :title="link.longUrl">{{ link.longUrl }}</p>
      <p v-if="link.error" class="form-error">{{ link.error }}</p>
    </div>

    <div class="link-card__meta">
      <div class="metric">
        <span class="metric__value">{{ link.totalClicks ?? 0 }}</span>
        <span class="metric__label">cliques</span>
      </div>

      <div class="link-card__actions" v-if="link.code">
        <button class="link-action" type="button" @click="$emit('toggle', link)">
          {{ link.isActive ? 'Desativar' : 'Ativar' }}
        </button>
        <button class="link-action link-action--danger" type="button" @click="$emit('remove', link)">Excluir</button>
      </div>
    </div>
  </article>
</template>
<script setup lang="ts">
export type LinkItem = {
  requestId?: string;
  code?: string;
  shortUrl?: string;
  longUrl: string;
  status: string;
  isActive?: boolean;
  createdAt?: string;
  totalClicks?: number;
  pending?: boolean;
  error?: string;
};

const props = defineProps<{ link: LinkItem }>();
defineEmits<{ toggle: [link: LinkItem]; remove: [link: LinkItem] }>();
const copied = ref(false);

const tone = computed(() => {
  if (props.link.status === 'active') return 'ok';
  if (props.link.status === 'pending') return 'warn';
  if (props.link.status === 'failed') return 'bad';
  return 'neutral';
});

const statusLabel = computed(() => {
  const map: Record<string, string> = { active: 'Ativo', pending: 'Pendente', failed: 'Falhou', inactive: 'Inativo', expired: 'Expirado' };
  return map[props.link.status] || props.link.status;
});

const formatDate = (value?: string) => {
  if (!value) return 'agora';
  try { return new Date(value).toLocaleString('pt-BR'); } catch { return value; }
};

const copy = async () => {
  if (!props.link.shortUrl) return;
  try {
    await navigator.clipboard.writeText(props.link.shortUrl);
    copied.value = true;
    setTimeout(() => (copied.value = false), 1500);
  } catch {
    copied.value = false;
  }
};
</script>
