<script setup>
import { onMounted, ref, watch } from 'vue'
import { LoaderCircle, Paperclip, Send, X } from 'lucide-vue-next'
import {
  FORMATOS_ACEITOS,
  formatarTamanhoArquivo,
  validarArquivos,
  selecionarImagensColadas,
} from '../../utils/anexosMensagem'

const props = defineProps({
  aberto: { type: Boolean, default: false },
  enviando: { type: Boolean, default: false },
  erro: { type: String, default: '' },
  categorias: { type: Array, default: () => [] },
  carregandoCategorias: { type: Boolean, default: false },
})

const emitir = defineEmits(['fechar', 'enviar', 'tentar-categorias'])

const titulo = defineModel('titulo', { type: String, default: '' })
const descricao = defineModel('descricao', { type: String, default: '' })
const arquivos = defineModel('arquivos', { type: Array, default: () => [] })
const erroArquivos = ref('')
const seletorArquivos = ref(null)
const categoriaId = defineModel('categoriaId', { type: [Number, String], default: '' })

function abrirSeletorArquivos() {
  seletorArquivos.value?.click()
}

const arrastandoArquivos = ref(false)
let niveisArraste = 0

function adicionarArquivos(selecionados) {
  if (props.enviando || selecionados.length === 0) return

  try {
    const novosArquivos = [...arquivos.value, ...selecionados]
    validarArquivos(novosArquivos)
    arquivos.value = novosArquivos
    erroArquivos.value = ''
  } catch (falha) {
    erroArquivos.value = falha.message
  }
}

function selecionarArquivos(evento) {
  const selecionados = Array.from(evento.target.files ?? [])
  evento.target.value = ''
  adicionarArquivos(selecionados)
}

function entrarNaArea(evento) {
  if (props.enviando || !evento.dataTransfer?.types.includes('Files')) return

  niveisArraste += 1
  arrastandoArquivos.value = true
}

function sairDaArea() {
  niveisArraste = Math.max(0, niveisArraste - 1)
  arrastandoArquivos.value = niveisArraste > 0
}

function soltarArquivos(evento) {
  niveisArraste = 0
  arrastandoArquivos.value = false
  adicionarArquivos(Array.from(evento.dataTransfer?.files ?? []))
}

function colarArquivos(evento) {
  if (props.enviando) return

  selecionarImagensColadas(evento, adicionarArquivos)
}

function removerArquivo(indice) {
  arquivos.value = arquivos.value.filter((_, posicao) => posicao !== indice)
  erroArquivos.value = ''
}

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
      class="cabecalho-dialogo hd:flex hd:items-center hd:justify-between hd:gap-4 hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:px-6 hd:py-5"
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
      class="formulario-chamado hd:space-y-5 hd:p-6"
      :aria-busy="enviando"
      @paste="colarArquivos"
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
        <label for="novo-chamado-categoria" class="hd:block hd:text-sm hd:font-semibold">
          Categoria
        </label>

        <select
          id="novo-chamado-categoria"
          v-model="categoriaId"
          required
          :disabled="enviando || carregandoCategorias || !categorias.length"
          class="hd:mt-2 hd:block hd:w-full hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2.5 hd:text-base hd:disabled:bg-slate-100"
        >
          <option value="" disabled>
            {{ carregandoCategorias ? 'Carregando categorias…' : 'Selecione a categoria' }}
          </option>
          <option v-for="categoria in categorias" :key="categoria.id" :value="categoria.id">
            {{ categoria.nome }}
          </option>
        </select>

        <p v-if="!carregandoCategorias && !categorias.length" role="status"
          class="hd:mt-2 hd:mb-0 hd:text-sm hd:text-slate-600">
          Nenhuma categoria disponível.
          <button type="button" class="hd:text-marca" @click="emitir('tentar-categorias')">
            Tentar novamente
          </button>
        </p>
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

      <div class="hd:space-y-3">
        <input
          ref="seletorArquivos"
          type="file"
          hidden
          multiple
          :accept="FORMATOS_ACEITOS"
          :disabled="enviando"
          @change="selecionarArquivos"
        />

        <div
          class="hd:flex hd:flex-wrap hd:items-center hd:gap-x-3 hd:gap-y-2 hd:rounded-xl hd:border hd:border-dashed hd:p-3"
          :class="arrastandoArquivos
            ? 'hd:border-blue-500 hd:bg-blue-50'
            : 'area-anexos'"
          @dragenter="entrarNaArea"
          @dragover.prevent
          @dragleave="sairDaArea"
          @drop.prevent="soltarArquivos"
        >
          <button
            type="button"
            :disabled="enviando"
            aria-describedby="novo-chamado-formatos"
            class="hd:inline-flex hd:items-center hd:gap-2 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:font-semibold hd:text-slate-700 hd:hover:border-blue-300 hd:hover:bg-blue-50 hd:disabled:opacity-50"
            @click="abrirSeletorArquivos"
          >
            <Paperclip :size="17" aria-hidden="true" />
            Anexar arquivos
          </button>

          <p id="novo-chamado-formatos" class="hd:m-0 hd:text-xs hd:text-slate-600">
            Arraste arquivos para cá, clique em Anexar arquivos ou cole um print com Ctrl + V.
            Até 3 arquivos de 10 MB cada. PNG, JPG, JPEG, PDF, TXT, MP4 ou EXE.
          </p>
        </div>

        <ul v-if="arquivos.length" class="hd:m-0 hd:list-none hd:space-y-2 hd:p-0">
          <li
            v-for="(arquivo, indice) in arquivos"
            :key="indice"
            class="hd:flex hd:items-center hd:gap-3 hd:rounded-lg hd:border hd:border-solid hd:border-slate-200 hd:bg-slate-50 hd:px-3 hd:py-2"
          >
            <Paperclip :size="17" class="hd:shrink-0 hd:text-slate-500" aria-hidden="true" />

            <div class="hd:min-w-0 hd:flex-1">
              <p class="hd:m-0 hd:truncate hd:text-sm hd:font-medium" :title="arquivo.name">
                {{ arquivo.name }}
              </p>
              <p class="hd:m-0 hd:text-xs hd:text-slate-600">
                {{ formatarTamanhoArquivo(arquivo.size) }}
              </p>
            </div>

            <button
              type="button"
              :disabled="enviando"
              :aria-label="`Remover ${arquivo.name}`"
              title="Remover arquivo"
              class="hd:flex hd:size-8 hd:shrink-0 hd:items-center hd:justify-center hd:rounded-md hd:border-0 hd:bg-transparent hd:p-0 hd:text-slate-600 hd:hover:bg-red-50 hd:hover:text-red-700 hd:disabled:opacity-50"
              @click="removerArquivo(indice)"
            >
              <X :size="17" aria-hidden="true" />
            </button>
          </li>
        </ul>

        <p v-if="erroArquivos" role="alert" class="hd:m-0 hd:text-sm hd:text-red-700">
          {{ erroArquivos }}
        </p>
      </div>

      <p
        v-if="erro"
        role="alert"
        class="hd:m-0 hd:rounded-lg hd:bg-red-50 hd:p-3 hd:text-sm hd:text-red-700"
      >
        {{ erro }}
      </p>

      <footer class="rodape-dialogo hd:flex hd:flex-wrap hd:justify-end hd:gap-3">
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
          :disabled="enviando || carregandoCategorias || !categorias.length"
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
.dialogo {
  border: 1px solid #bfdbfe;
  background: linear-gradient(180deg, #eff6ff 0, white 110px);
}
.cabecalho-dialogo { border-bottom-color: #dbeafe; }
.cabecalho-dialogo h2 { color: #1e3a8a; }
.formulario-chamado label { color: #1e40af; }
.formulario-chamado select :is(input[type='text'], textarea):focus-visible {
  outline: 2px solid #2563eb;
  outline-offset: 2px;
}
.area-anexos { border-color: #bfdbfe; background: #f5f9ff; }
.rodape-dialogo { border-top: 1px solid #dbeafe; padding-top: 16px; }
</style>
