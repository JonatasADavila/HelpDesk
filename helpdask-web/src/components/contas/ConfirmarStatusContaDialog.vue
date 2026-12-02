<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { UserCheck, UserX } from 'lucide-vue-next'

const props = defineProps({
  conta: { type: Object, required: true },
  enviando: { type: Boolean, default: false },
  erro: { type: String, default: '' },
})

const emitir = defineEmits(['fechar', 'confirmar'])
const dialogo = ref(null)
const vaiDesativar = computed(() => props.conta.ativa)
const titulo = computed(() => vaiDesativar.value ? 'Desativar conta' : 'Ativar conta')

onMounted(() => dialogo.value?.showModal())
onBeforeUnmount(() => dialogo.value?.close())

function fechar() {
  if (!props.enviando) emitir('fechar')
}
</script>

<template>
  <dialog
    ref="dialogo"
    aria-labelledby="titulo-confirmar-status"
    aria-describedby="descricao-confirmar-status"
    class="confirmacao-status hd:m-auto hd:rounded-2xl hd:border-0 hd:bg-white hd:p-0 hd:font-sans hd:text-titulo hd:shadow-xl hd:backdrop:bg-slate-950/45"
    @cancel.prevent="fechar"
  >
    <div class="hd:p-6">
      <div class="hd:flex hd:items-start hd:gap-3">
        <span
          class="hd:flex hd:size-10 hd:shrink-0 hd:items-center hd:justify-center hd:rounded-xl"
          :class="vaiDesativar ? 'hd:bg-red-50 hd:text-red-700' : 'hd:bg-green-50 hd:text-green-700'"
        >
          <UserX v-if="vaiDesativar" :size="20" aria-hidden="true" />
          <UserCheck v-else :size="20" aria-hidden="true" />
        </span>

        <div class="hd:min-w-0">
          <h2 id="titulo-confirmar-status" class="hd:m-0 hd:text-lg hd:font-bold">
            {{ titulo }}
          </h2>
          <p class="hd:mb-0 hd:mt-1 hd:break-words hd:text-sm hd:font-semibold">
            {{ conta.nomeCompleto }}
          </p>
        </div>
      </div>

      <p id="descricao-confirmar-status" class="hd:mb-0 hd:mt-4 hd:text-sm hd:leading-6 hd:text-slate-600">
        A mudança será aplicada quando você salvar as alterações da conta.
      </p>

      <p v-if="erro" role="alert" class="hd:mb-0 hd:mt-3 hd:text-sm hd:text-red-700">
        {{ erro }}
      </p>

      <footer class="hd:mt-5 hd:flex hd:flex-wrap hd:justify-end hd:gap-3 hd:border-0 hd:border-t hd:border-solid hd:border-slate-200 hd:pt-4">
        <button
          type="button"
          autofocus
          :disabled="enviando"
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold hd:text-slate-700 hd:hover:bg-slate-50 hd:disabled:opacity-50"
          @click="fechar"
        >
          Cancelar
        </button>

        <button
          type="button"
          :disabled="enviando"
          class="hd:rounded-lg hd:border-0 hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold hd:text-white hd:disabled:opacity-50"
          :class="vaiDesativar ? 'hd:bg-red-700 hd:hover:bg-red-800' : 'hd:bg-green-700 hd:hover:bg-green-800'"
          @click="emitir('confirmar', conta)"
        >
          {{ enviando ? 'Salvando...' : titulo }}
        </button>
      </footer>
    </div>
  </dialog>
</template>

<style scoped>
.confirmacao-status {
  width: min(440px, calc(100% - 32px));
  max-height: 90dvh;
  overflow-y: auto;
}
</style>
