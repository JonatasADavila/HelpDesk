<script setup>
import { computed } from 'vue';
import { RouterLink, useRoute } from 'vue-router';
import { resolverVisaoChamados } from '../../services/permissoes'

const props = defineProps({
  params: {
    type: Object,
    required: true
  }
})

const rota = useRoute();
const chamado = computed(() => props.params.data);

const destino = computed(() => ({
  name: 'chamado-detalhes',
  params: { id: chamado.value?.id },
  query: {
    visao: resolverVisaoChamados(rota.query.visao),
    origemConta: props.params.context?.origemConta,
  },
}));
</script>

<template>
  <RouterLink
    v-if="chamado"
    :to="destino"
    class="abrir-detalhes"
    :aria-label="'Abrir detalhes do chamado ' + chamado.numeroExibicao"
    title="Abrir detalhes"
    @click.stop
  >
    <svg
      width="24"
      height="24"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="2"
      stroke-linecap="round"
      stroke-linejoin="round"
      aria-hidden="true"
      focusable="false"
    >

      <path d="M 9 6 L 15 12 L 9 18" />
    </svg>
  </RouterLink>
</template>

<style scoped>
.abrir-detalhes {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  flex-shrink: 0;
  width: 36px;
  height: 36px;
  border: 1px solid var(--cor-borda);
  border-radius: 50%;
  color: var(--cor-primaria);
  background: #fff;
  text-decoration: none;
}

.abrir-detalhes:hover {
  border-color: var(--cor-primaria);
  background: #edf4f8;
}

.abrir-detalhes:focus-visible {
  outline: 2px solid var(--cor-primaria);
  outline-offset: 2px;
}
</style>
