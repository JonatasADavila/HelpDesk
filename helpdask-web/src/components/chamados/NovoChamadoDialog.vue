<script setup>
import { onMounted, ref, watch } from 'vue'
import { LoaderCircle, Send, X } from 'lucide-vue-next'

const props = defineProps({
  aberto: { type: Boolean, default: false },
  enviando: { type: Boolean, default: false },
  erro: { type: String, default: '' },
})

const emitir = defineEmits(['fechar', 'enviar'])

const titulo = defineModel('titulo', { type: String, default: '' })
const descricao = defineModel('descricao', { type: String, default: '' })

const dialogo = ref(null)

function sincronizarDialogo() {
  const elemento = dialogo.value
  if (!elemento) return

  if (props.aberto && !elemento.open) {
    elemento.showModal()
  } else if (!props.aberto && elemento.open) {
    elemento.close()
  }
}

function solicitarFechamento() {
  if (!props.enviando) emitir('fechar')
}

watch(() => props.aberto, sincronizarDialogo, { flush: 'post' })
onMounted(sincronizarDialogo)
</script>

<template>
  <dialog
    ref="dialogo"
    class="dialogo hd:m-auto hd:rounded-2xl hd:border-0 hd:bg-white hd:p-0 hd:font-sans hd:text-titulo hd:shadow-xl"
    aria-labelledby="titulo-novo-chamado"
    @cancel.prevent="solicitarFechamento"
    @close="emitir('fechar')"
  >
    <header
      class="hd:flex hd:items-center hd:justify-between hd:gap-4 hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:px-6 hd:py-5"
    >
      <div>
        <h2
          id="titulo-novo-chamado"
          class="hd:m-0 hd:text-xl hd:font-bold"
        >
          Novo chamado
        </h2>

        <p class="hd:m-0 hd:mt-1 hd:text-sm hd:text-slate-500">
          Conte o que aconteceu para a equipe ajudar.
        </p>
      </div>

      <button
        type="button"
        class="hd:flex hd:size-9 hd:shrink-0 hd:items-center hd:justify-center hd:rounded-lg hd:border-0 hd:bg-white hd:p-0 hd:text-slate-500 hd:hover:bg-slate-100 hd:disabled:opacity-50"
        aria-label="Fechar formulário"
        :disabled="enviando"
        @click="solicitarFechamento"
      >
        <X :size="20" aria-hidden="true" />
      </button>
    </header>

    <form
      class="hd:space-y-5 hd:p-6"
      :aria-busy="enviando"
      @submit.prevent="emitir('enviar')"
    >
      <div>
        <label
          for="novo-chamado-titulo"
          class="hd:block hd:text-sm hd:font-semibold"
        >
          Título do problema
        </label>

        <input
          id="novo-chamado-titulo"
          v-model="titulo"
          type="text"
          maxlength="100"
          required
          autofocus
          :disabled="enviando"
          class="hd:mt-2 hd:block hd:w-full hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2.5 hd:text-base hd:disabled:bg-slate-100"
        />
      </div>

      <div>
        <label
          for="novo-chamado-descricao"
          class="hd:block hd:text-sm hd:font-semibold"
        >
          Descrição
        </label>

        <textarea
          id="novo-chamado-descricao"
          v-model="descricao"
          rows="6"
          maxlength="2000"
          required
          :disabled="enviando"
          class="hd:mt-2 hd:block hd:w-full hd:resize-y hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2.5 hd:text-base hd:disabled:bg-slate-100"
        ></textarea>
      </div>

      <p
        v-if="erro"
        role="alert"
        class="hd:m-0 hd:rounded-lg hd:bg-red-50 hd:p-3 hd:text-sm hd:text-red-700"
      >
        {{ erro }}
      </p>

      <footer class="hd:flex hd:justify-end hd:gap-3 hd:pt-2">
        <button
          type="button"
          :disabled="enviando"
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold hd:text-slate-700 hd:hover:bg-slate-50 hd:disabled:opacity-50"
          @click="solicitarFechamento"
        >
          Cancelar
        </button>

        <button
          type="submit"
          :disabled="enviando"
          class="hd:flex hd:items-center hd:gap-2 hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold hd:text-white hd:hover:bg-blue-700 hd:disabled:cursor-wait hd:disabled:opacity-60"
        >
          <LoaderCircle
            v-if="enviando"
            :size="18"
            class="hd:animate-spin"
            aria-hidden="true"
          />
          <Send v-else :size="18" aria-hidden="true" />

          {{ enviando ? 'Enviando...' : 'Abrir chamado' }}
        </button>
      </footer>
    </form>
  </dialog>
</template>

<style scoped>
.dialogo {
  width: min(640px, calc(100% - 32px));
  max-width: none;
  max-height: calc(100dvh - 32px);
  overflow-y: auto;
}

.dialogo::backdrop {
  background: rgb(15 23 42 / 45%);
}
</style>
