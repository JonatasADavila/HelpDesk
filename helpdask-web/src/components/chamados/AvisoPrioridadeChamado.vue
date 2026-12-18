<script setup>
import { onBeforeUnmount, onMounted, ref, useId } from 'vue'
import { TriangleAlert } from 'lucide-vue-next'

const emitir = defineEmits(['decidir'])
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
      class="aviso-prioridade hd:m-auto hd:overflow-hidden hd:rounded-2xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-0 hd:font-sans hd:text-slate-900 hd:shadow-xl"
      @cancel.prevent="emitir('decidir', false)"
    >
      <div class="hd:flex hd:items-start hd:gap-3 hd:p-5">
        <span class="hd:grid hd:size-10 hd:shrink-0 hd:place-items-center hd:rounded-xl hd:bg-amber-100 hd:text-amber-800">
          <TriangleAlert :size="20" aria-hidden="true" />
        </span>
        <div>
          <h2 :id="tituloId" class="hd:m-0 hd:text-xl hd:font-bold">Prioridade a classificar</h2>
          <p :id="descricaoId" class="hd:mb-0 hd:mt-2 hd:text-sm hd:text-slate-600">
            Você ainda não classificou a prioridade deste chamado. Para marcar como Resolvido, salve a classificação primeiro.
          </p>
        </div>
      </div>

      <footer class="hd:flex hd:flex-wrap hd:justify-end hd:gap-2 hd:border-0 hd:border-t hd:border-solid hd:border-slate-200 hd:bg-slate-50 hd:px-5 hd:py-3">
        <button
          type="button"
          autofocus
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-slate-700"
          @click="emitir('decidir', false)"
        >
          Continuar no chamado
        </button>
        <button
          type="button"
          class="hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-white hd:hover:bg-blue-700"
          @click="emitir('decidir', true)"
        >
          Sair mesmo assim
        </button>
      </footer>
    </dialog>
  </Teleport>
</template>

<style scoped>
.aviso-prioridade {
  width: min(480px, calc(100% - 32px));
  max-height: calc(100dvh - 32px);
  overflow-y: auto;
  border-color: #bfdbfe;
  background: linear-gradient(180deg, #eff6ff 0, white 110px);
}

.aviso-prioridade h2 {
  color: #1e3a8a;
}

.aviso-prioridade footer {
  border-top-color: #dbeafe;
  background: white;
}

.aviso-prioridade::backdrop {
  background: rgb(15 23 42 / 45%);
}
</style>
