<template>
  <form class="card form-card" @submit.prevent="submit">
    <div class="stack stack--tight">
      <p class="eyebrow">Criar link</p>
      <h2 class="section-title">Encurte uma URL</h2>
      <p class="muted">A criação é assíncrona: o pedido entra na fila e o link aparece como pendente até ser validado.</p>
    </div>

    <BaseInput v-model="url" label="URL de destino" placeholder="https://exemplo.com/minha-pagina" autocomplete="off" />
    <p v-if="error" class="form-error" role="alert">{{ error }}</p>

    <div class="form-actions">
      <BaseButton type="submit" :disabled="loading">{{ loading ? 'Enfileirando...' : 'Encurtar' }}</BaseButton>
      <span class="muted small">POST /api/links → 202 Accepted</span>
    </div>
  </form>
</template>
<script setup lang="ts">
const emit = defineEmits<{ created: [payload: { requestId: string; longUrl: string }] }>();
const api = useApi();
const url = ref('');
const loading = ref(false);
const error = ref('');

const submit = async () => {
  error.value = '';
  loading.value = true;
  try {
    const res = await api.request<{ requestId: string; status: string; longUrl: string }>('/api/links', {
      method: 'POST',
      body: JSON.stringify({ longUrl: url.value })
    });
    emit('created', { requestId: res.requestId, longUrl: res.longUrl || url.value });
    url.value = '';
  } catch (e: any) {
    error.value = e?.message || 'Não foi possível enviar a solicitação.';
  } finally {
    loading.value = false;
  }
};
</script>
