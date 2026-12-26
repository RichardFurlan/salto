<template>
  <span class="badge" :class="`badge--${tone}`"><slot /></span>
</template>
<script setup lang="ts">
withDefaults(defineProps<{ tone?: 'neutral' | 'ok' | 'warn' | 'bad' }>(), { tone: 'neutral' });
</script>
