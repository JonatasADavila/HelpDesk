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
const urls = new Map()

let controle = null
let ativo = true

function limpar() {
  controle?.abort()
  controle = null
  baixando.value = null
  erro.value = ''

  for (const [url, temporizador] of urls) {
    clearTimeout(temporizador)
    URL.revokeObjectURL(url)
  }

  urls.clear()
}



async function baixar(anexo) {
  if (baixando.value !== null) return

  const atual = new AbortController()
  controle = atual

  const email = usuarioAtual.value?.email
  baixando.value = anexo.id
  erro.value = ''

  try {
    const parametros = new URLSearchParams({
      meus: String(props.visao === 'meus'),
    })

    const endereco =
      '/api/chamados/' + encodeURIComponent(props.chamadoId) +
      (props.naDescricao ? '/anexos/' : '/mensagens/anexos') +
      encodeURIComponent(anexo.id) + '?' + parametros.toString()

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

    if (!ativo || atual.signal.aborted || email !== usuarioAtual.value?.email) {
      return
    }

    if (arquivo.size !== anexo.tamanhoBytes) {
      throw new Error('Tamanho de arquivo inválido.')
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

    erro.value = 'Não foi possível baixar o arquivo. Tente novamente.'
    console.error('Erro ao baixar anexo:', falha)
  } finally {
    if (controle === atual) {
      baixando.value = null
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

        {{ baixando === anexo.id ? 'Baixando...' : 'Baixar' }}
      </button>
    </li>
  </ul>

  <p v-if="erro" role="alert" class="erro-anexo">{{ erro }}</p>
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
