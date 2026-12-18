<script setup>
import { onBeforeUnmount, onMounted, ref, useId } from 'vue'
import { Trash2 } from 'lucide-vue-next'

defineProps({
  equipamento: { type: Object, required: true },
  removendo: { type: Boolean, default: false },
  erro: { type: String, default: '' },
})

const emitir = defineEmits(['cancelar', 'confirmar'])
const dialogo = ref(null)
const tituloId = useId()
const descricaoId = useId()

onMounted(() => dialogo.value?.showModal())
onBeforeUnmount(() => dialogo.value?.close())
</script>

<template>
  <Teleport to="body">
    <dialog
      ref="dialogo"
      :aria-labelledby="tituloId"
      :aria-describedby="descricaoId"
      class="confirmar-remocao hd:m-auto hd:overflow-hidden hd:rounded-2xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-0 hd:font-sans hd:text-slate-900 hd:shadow-xl"
      @cancel.prevent="!removendo && emitir('cancelar')"
    >
      <div class="hd:p-5 hd:sm:p-6">
        <div class="hd:flex hd:items-start hd:gap-3">
          <span class="hd:grid hd:size-10 hd:shrink-0 hd:place-items-center hd:rounded-xl hd:bg-rose-100 hd:text-rose-700">
            <Trash2 :size="20" aria-hidden="true" />
          </span>
          <div>
            <h2 :id="tituloId" class="hd:m-0 hd:text-xl hd:font-bold">Remover equipamento?</h2>
            <p :id="descricaoId" class="hd:mb-0 hd:mt-1 hd:text-sm hd:text-slate-600">
              O equipamento será excluído da lista desta conta.
            </p>
          </div>
        </div>

        <div class="hd:mt-4 hd:rounded-lg hd:border hd:border-solid hd:border-slate-200 hd:bg-slate-50 hd:px-3 hd:py-2.5 hd:[overflow-wrap:anywhere]">
          <p class="hd:m-0 hd:text-sm hd:font-semibold">{{ equipamento.tipo }}</p>
          <p
            v-if="equipamento.detalhes?.modelo || equipamento.descricao"
            class="hd:mb-0 hd:mt-1 hd:text-sm hd:text-slate-600"
          >
            {{ equipamento.detalhes?.modelo || equipamento.descricao }}
          </p>
        </div>

        <p v-if="erro" role="alert" class="hd:mb-0 hd:mt-3 hd:text-sm hd:text-rose-700">{{ erro }}</p>
      </div>

      <footer class="hd:flex hd:flex-wrap hd:justify-end hd:gap-2 hd:border-0 hd:border-t hd:border-solid hd:border-slate-200 hd:bg-slate-50 hd:px-5 hd:py-3 hd:sm:px-6">
        <button
          type="button"
          :disabled="removendo"
          autofocus
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-slate-700 hd:hover:bg-slate-100"
          @click="emitir('cancelar')"
        >
          Cancelar
        </button>
        <button
          type="button"
          :disabled="removendo"
          class="hd:rounded-lg hd:border-0 hd:bg-rose-700 hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-white hd:hover:bg-rose-800 hd:disabled:opacity-60"
          @click="emitir('confirmar')"
        >
          {{ removendo ? 'Removendo...' : 'Remover equipamento' }}
        </button>
      </footer>
    </dialog>
  </Teleport>
</template>

<style scoped>
.confirmar-remocao {
  width: min(440px, calc(100% - 32px));
}

.confirmar-remocao::backdrop {
  background: rgb(15 23 42 / 45%);
}
</style>