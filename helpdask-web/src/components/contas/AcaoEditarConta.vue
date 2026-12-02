<script setup>
defineProps({
  params: { type: Object, required: true },
})
</script>

<template>
  <button
    v-if="params.data && !params.data.perfis?.includes('AdministradorPrincipal')"
    type="button"
    class="hd:rounded-md hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-1.5 hd:text-sm hd:font-semibold hd:text-marca hd:hover:bg-blue-50"
    :aria-label="'Editar conta de ' + params.data.nomeCompleto"
    @click.stop="params.editar(params.data)"
  >
    Editar
  </button>
</template>
