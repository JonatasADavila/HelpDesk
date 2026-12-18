<script setup>
import { RouterLink } from 'vue-router'
import { ChevronRight } from 'lucide-vue-next'

defineProps({ params: { type: Object, required: true } })
</script>

<template>
  <RouterLink
    v-if="params.data"
    :to="{ name: 'conta-detalhes', params: { id: params.data.id } }"
    :aria-label="`Abrir detalhes de ${params.data.nomeCompleto}`"
    class="hd:grid hd:size-9 hd:place-items-center hd:rounded-lg hd:text-marca hd:hover:bg-blue-50"
    @click.stop
  >
    <ChevronRight :size="22" aria-hidden="true" />
  </RouterLink>
</template>