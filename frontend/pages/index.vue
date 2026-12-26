<template>
  <AppShell :username="auth.user.value?.username" @logout="logout">
    <section class="hero hero--compact">
      <div>
        <p class="eyebrow">Painel</p>
        <h1 class="hero__title">Seus links, <span class="hero__accent">em tempo real</span>.</h1>
        <p class="hero__lead">Ao encurtar, o pedido entra na fila e o status muda para ativo assim que o worker valida e grava no PostgreSQL.</p>
      </div>
      <div class="hero__stats">
        <div class="mini-stat"><span class="mini-stat__value">{{ links.length }}</span><span class="mini-stat__label">links</span></div>
        <div class="mini-stat"><span class="mini-stat__value">{{ totalClicks }}</span><span class="mini-stat__label">cliques</span></div>
        <div class="mini-stat"><span class="mini-stat__value">{{ pendingCount }}</span><span class="mini-stat__label">pendentes</span></div>
      </div>
    </section>

    <LinkCreateForm @created="onCreated" />

    <LinksDashboard
      :links="links"
      :loading="loading"
      :error="loadError"
      :connected="signalR.connected.value"
      @refresh="loadLinks"
      @toggle="toggleLink"
      @remove="removeLink"
    />
  </AppShell>
</template>

<script setup lang="ts">
import type { LinkItem } from '~/components/molecules/LinkCard.vue';

type LinkResponse = { code: string; shortUrl: string; longUrl: string; status: string; isActive: boolean; createdAt: string; expiresAt: string; totalClicks: number; };
type LinkListResponse = { items: LinkResponse[] };

definePageMeta({ middleware: 'auth' });

const auth = useAuth();
const api = useApi();
const router = useRouter();
const signalR = useSignalR();

const links = ref<LinkItem[]>([]);
const loading = ref(false);
const loadError = ref('');

const pendingCount = computed(() => links.value.filter(l => l.status === 'pending').length);
const totalClicks = computed(() => links.value.reduce((acc, l) => acc + (l.totalClicks || 0), 0));

const toItem = (r: LinkResponse): LinkItem => ({ code: r.code, shortUrl: r.shortUrl, longUrl: r.longUrl, status: r.status, isActive: r.isActive, createdAt: r.createdAt, totalClicks: r.totalClicks, pending: false });

const loadLinks = async () => {
  loading.value = true;
  loadError.value = '';
  try {
    const res = await api.request<LinkListResponse>('/api/links');
    const fresh = (res.items || []).map(toItem);
    const pending = links.value.filter(l => l.pending && !fresh.some(f => f.code && f.code === l.code));
    links.value = [...pending, ...fresh];
  } catch (e: any) {
    if (e?.status === 401) { auth.clear(); await router.replace('/login'); return; }
    loadError.value = e?.message || 'Falha ao carregar links.';
  } finally {
    loading.value = false;
  }
};

const onCreated = (payload: { requestId: string; longUrl: string }) => {
  links.value.unshift({ requestId: payload.requestId, longUrl: payload.longUrl, status: 'pending', pending: true, totalClicks: 0, createdAt: new Date().toISOString() });
};

const toggleLink = async (link: LinkItem) => {
  if (!link.code) return;
  try {
    const res = await api.request<LinkResponse>(`/api/links/${encodeURIComponent(link.code)}`, { method: 'PATCH', body: JSON.stringify({ isActive: !link.isActive }) });
    const idx = links.value.findIndex(l => l.code === link.code);
    if (idx >= 0) links.value[idx] = toItem(res);
  } catch (e: any) { loadError.value = e?.message || 'Falha ao atualizar link.'; }
};

const removeLink = async (link: LinkItem) => {
  if (!link.code) return;
  try {
    await api.request<void>(`/api/links/${encodeURIComponent(link.code)}`, { method: 'DELETE' });
    links.value = links.value.filter(l => l.code !== link.code);
  } catch (e: any) { loadError.value = e?.message || 'Falha ao excluir link.'; }
};

const logout = async () => {
  await signalR.disconnect();
  auth.clear();
  await router.replace('/login');
};

const buildSignalRHandlers = () => ({
  onCreated: (event: { requestId: string; code: string; shortUrl: string; longUrl: string; status?: string; createdAt: string }) => {
    const item: LinkItem = { requestId: event.requestId, code: event.code, shortUrl: event.shortUrl, longUrl: event.longUrl, status: event.status || 'active', isActive: true, createdAt: event.createdAt, totalClicks: 0, pending: false };
    const pendingIndex = links.value.findIndex(link => link.requestId === event.requestId);
    if (pendingIndex >= 0) {
      links.value[pendingIndex] = { ...links.value[pendingIndex], ...item };
      return;
    }
    const existingIndex = links.value.findIndex(link => link.code === event.code);
    if (existingIndex >= 0) links.value[existingIndex] = { ...links.value[existingIndex], ...item };
    else links.value.unshift(item);
  },
  onFailed: (event: { requestId: string; reason: string }) => {
    const pendingIndex = links.value.findIndex(link => link.requestId === event.requestId);
    if (pendingIndex >= 0) links.value[pendingIndex] = { ...links.value[pendingIndex], status: 'failed', pending: false, error: event.reason };
  },
  onStats: (event: { code: string; totalClicks: number }) => {
    const linkIndex = links.value.findIndex(link => link.code === event.code);
    if (linkIndex >= 0) links.value[linkIndex] = { ...links.value[linkIndex], totalClicks: event.totalClicks };
  }
});

onMounted(async () => {
  await loadLinks();
  await signalR.connect(buildSignalRHandlers());
});

onBeforeUnmount(async () => { await signalR.disconnect(); });
</script>
