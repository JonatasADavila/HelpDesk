<script setup>
import { onBeforeUnmount, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { Download, LoaderCircle, Paperclip } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { usuarioAtual } from '../../services/sessao'
import { formatarTamanhoArquivo } from '../../utils/anexosMensagem'

const props = defineProps({
  chamadoId: { type: Number, required: true },
  visao: { type: String, required: true },
  anexos: { type: Array, required: true },
  naDescricao: { type: Boolean, default: false },
})

const router = useRouter()
const baixando = ref(null)
const erro = ref('')
const dialogoImagem = ref(null)
const imagemAberta = ref(null)
const abrindoPrevia = ref(false)

function podeVisualizar(anexo) {
  return [
    'image/png',
    'image/jpeg',
    'application/pdf',
    'video/mp4',
    'audio/mpeg',
    'text/plain',
  ].includes(anexo.tipoConteudo)
}

function fecharPrevia() {
  dialogoImagem.value?.close()

  if (imagemAberta.value?.url) {
    URL.revokeObjectURL(imagemAberta.value.url)
  }

  imagemAberta.value = null
}
const urls = new Map()

let controle = null
let ativo = true

function limpar() {
  controle?.abort()
  controle = null
  baixando.value = null
  abrindoPrevia.value = false
  fecharPrevia()
  erro.value = ''

  for (const [url, temporizador] of urls) {
    clearTimeout(temporizador)
    URL.revokeObjectURL(url)
  }

  urls.clear()
}

async function baixar(anexo, visualizar = false) {
  if (baixando.value !== null || (visualizar && !podeVisualizar(anexo))) return

  const atual = new AbortController()
  controle = atual

  const email = usuarioAtual.value?.email
  baixando.value = anexo.id
  abrindoPrevia.value = visualizar
  erro.value = ''

  try {
    const parametros = new URLSearchParams({
      meus: String(props.visao === 'meus'),
    })

    const endereco =
      '/api/chamados/' + encodeURIComponent(props.chamadoId) +
      (props.naDescricao ? '/anexos/' : '/mensagens/anexos/') +
      encodeURIComponent(anexo.id) +
      '?' + parametros.toString()

    const resposta = await requisitarApi(endereco, {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (!resposta.ok) {
      throw new Error('Anexo indisponível ou sem acesso.')
    }

    const tipo = resposta.headers.get('Content-Type')?.split(';')[0].trim()
    if (tipo !== anexo.tipoConteudo) {
      throw new Error('Resposta de arquivo inválida.')
    }

    const arquivo = await resposta.blob()
    if (arquivo.size !== anexo.tamanhoBytes) {
      throw new Error('Tamanho de arquivo inválido.')
    }

    const mostrarTexto = visualizar && tipo === 'text/plain'
    const texto = mostrarTexto ? await arquivo.text() : null

    if (!ativo || atual.signal.aborted || email !== usuarioAtual.value?.email) {
      return
    }

    if (visualizar) {
      const dialogo = dialogoImagem.value
      if (!dialogo) return

      fecharPrevia()
      imagemAberta.value = {
        nome: anexo.nomeOriginal,
        tipo,
        texto,
        url: mostrarTexto ? null : URL.createObjectURL(arquivo),
      }
      dialogo.showModal()
      return
    }

    const url = URL.createObjectURL(arquivo)
    urls.set(url, setTimeout(() => {
      URL.revokeObjectURL(url)
      urls.delete(url)
    }, 1000))

    const link = document.createElement('a')
    link.href = url
    link.download = anexo.nomeOriginal
    document.body.append(link)

    try {
      link.click()
    } finally {
      link.remove()
    }
  } catch (falha) {
    if (!ativo || atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = visualizar
      ? 'Não foi possível abrir a prévia. Tente novamente.'
      : 'Não foi possível baixar o arquivo. Tente novamente.'

    console.error('Erro ao acessar anexo:', falha)
  } finally {
    if (controle === atual) {
      baixando.value = null
      abrindoPrevia.value = false
      controle = null
    }
  }
}

watch(
  [
    () => props.chamadoId,
    () => props.visao,
    () => JSON.stringify(props.anexos),
    () => usuarioAtual.value?.email,
  ],
  limpar,
  { flush: 'sync' },
)

onBeforeUnmount(() => {
  ativo = false
  limpar()
})
</script>

<template>
  <ul
    v-if="anexos.length"
    class="anexos-recebidos"
    aria-label="Anexos da mensagem"
  >
    <li v-for="anexo in anexos" :key="anexo.id">
      <Paperclip :size="18" aria-hidden="true" />

      <div class="dados-anexo">
        <span class="nome-anexo">{{ anexo.nomeOriginal }}</span>
        <span class="tamanho-anexo">
          {{ formatarTamanhoArquivo(anexo.tamanhoBytes) }}
        </span>
      </div>

      <button
        v-if="podeVisualizar(anexo)"
        type="button"
        :disabled="baixando !== null"
        :aria-label="'Visualizar ' + anexo.nomeOriginal"
        @click="baixar(anexo, true)"
      >
        {{ abrindoPrevia && baixando === anexo.id ? 'Abrindo...' : 'Visualizar' }}
      </button>

      <button
        type="button"
        :disabled="baixando !== null"
        :aria-label="'Baixar ' + anexo.nomeOriginal"
        @click="baixar(anexo)"
      >
        <LoaderCircle
          v-if="baixando === anexo.id"
          :size="16"
          class="hd:animate-spin"
          aria-hidden="true"
        />
        <Download v-else :size="16" aria-hidden="true" />

        {{ baixando === anexo.id && !abrindoPrevia ? 'Baixando...' : 'Baixar' }}
      </button>
    </li>
  </ul>

  <p v-if="erro" role="alert" class="erro-anexo">{{ erro }}</p>

  <dialog
    ref="dialogoImagem"
    :aria-label="'Prévia de ' + (imagemAberta?.nome ?? 'arquivo')"
    class="hd:m-auto hd:max-h-[90dvh] hd:w-[92vw] hd:max-w-5xl hd:rounded-xl hd:border-0 hd:bg-white hd:p-4 hd:shadow-xl hd:backdrop:bg-slate-950/70"
    @cancel.prevent="fecharPrevia"
  >
    <div v-if="imagemAberta">
      <div class="hd:mb-3 hd:flex hd:items-center hd:justify-between hd:gap-4">
        <p class="hd:m-0 hd:min-w-0 hd:truncate hd:text-sm hd:font-semibold">
          {{ imagemAberta.nome }}
        </p>
        <button
          type="button"
          autofocus
          class="hd:shrink-0 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:font-semibold hd:hover:bg-slate-100"
          @click="fecharPrevia"
        >
          Fechar
        </button>
      </div>

      <img
        v-if="imagemAberta.tipo.startsWith('image/')"
        :src="imagemAberta.url"
        :alt="imagemAberta.nome"
        class="hd:mx-auto hd:block hd:max-h-[75dvh] hd:max-w-full hd:object-contain"
      />

      <iframe
        v-else-if="imagemAberta.tipo === 'application/pdf'"
        :src="imagemAberta.url"
        :title="imagemAberta.nome"
        class="hd:block hd:h-[70dvh] hd:w-full hd:rounded-lg hd:border-0"
      ></iframe>

      <video
        v-else-if="imagemAberta.tipo === 'video/mp4'"
        :src="imagemAberta.url"
        controls
        playsinline
        preload="metadata"
        class="hd:mx-auto hd:block hd:max-h-[75dvh] hd:max-w-full"
      ></video>

      <audio
        v-else-if="imagemAberta.tipo === 'audio/mpeg'"
        :src="imagemAberta.url"
        controls
        preload="metadata"
        class="hd:block hd:w-full"
      ></audio>

      <pre
        v-else-if="imagemAberta.tipo === 'text/plain'"
        class="hd:m-0 hd:max-h-[70dvh] hd:overflow-auto hd:whitespace-pre-wrap hd:break-words hd:rounded-lg hd:bg-slate-50 hd:p-4 hd:text-sm"
      >{{ imagemAberta.texto }}</pre>
    </div>
  </dialog>
</template>

<style scoped>
.anexos-recebidos {
  display: grid;
  gap: 8px;
  margin: 10px 0 0;
  padding: 0;
  list-style: none;
}

.anexos-recebidos li {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 10px;
  border: 1px solid #dbe3ef;
  border-radius: 8px;
  background: rgb(255 255 255 / 80%);
  color: #1e40af;
}

.dados-anexo {
  display: grid;
  flex: 1;
  min-width: 0;
  gap: 3px;
}

.nome-anexo {
  font-size: 13px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

.tamanho-anexo {
  font-size: 12px;
  color: #64748b;
}

.anexos-recebidos button {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #bfdbfe;
  border-radius: 6px;
  padding: 6px 8px;
  background: white;
  color: #1e40af;
  font: inherit;
  font-size: 12px;
  cursor: pointer;
}

.anexos-recebidos button:hover:not(:disabled) {
  background: #eff6ff;
}

.anexos-recebidos button:disabled {
  cursor: wait;
  opacity: 0.6;
}

.erro-anexo {
  margin: 8px 0 0;
  color: #b91c1c;
  font-size: 13px;
}
</style>
