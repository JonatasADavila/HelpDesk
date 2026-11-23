import { reactive, watch } from 'vue'
import { usuarioAtual } from './sessao'

const rascunhos = new Map()

watch(
  () => usuarioAtual.value?.email,
  () => rascunhos.clear(),
  { flush: 'sync' },
)

export function obterRascunhoMensagem(chamadoId, notaInterna = false) {
  const tipo = notaInterna ? 'interna' : 'publica'
  const chave = String(chamadoId) + ':' + tipo

  if (!rascunhos.has(chave)) {
    rascunhos.set(
      chave,
      reactive({
        texto: '',
        arquivos: [],
        envio: null,
        enviando: false,
        erro: '',
      }),
    )
  }

  return rascunhos.get(chave)
}
