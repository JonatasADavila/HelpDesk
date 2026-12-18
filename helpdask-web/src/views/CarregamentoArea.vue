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
})

const emitir = defineEmits(['fechar', 'enviar'])

const titulo = defineModel('titulo', { type: String, default: '' })
const descricao = defineModel('descricao', { type: String, default: '' })
const arquivos = defineModel('arquivos', { type: Array, default: () => [] })
const erroArquivos = ref('')
const seletorArquivos = ref(null)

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
