<script setup>
import { computed, nextTick, onBeforeUnmount, ref, useId, watch } from 'vue'
import { useRouter } from 'vue-router'
import { LoaderCircle, RefreshCw, Send } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { usuarioAtual } from '../../services/sessao'
import { obterRascunhoMensagem } from '../../services/rascunhosMensagem'
import { formatarData } from '../../utils/formatarData'
import { obterIniciais } from '../../utils/iniciais'
import { corAvatar } from '../../utils/corAvatar'

const props = defineProps({
  chamadoId: { type: Number, required: true },
  visao: { type: String, required: true },
  emAba: { type: Boolean, default: false },
})

const router = useRouter()
const tituloId = useId()
const campoId = useId()
const lista = ref(null)
const mensagens = ref([])
const carregando = ref(false)
const carregado = ref(false)
const erro = ref('')
const podeEnviar = ref(false)
const situacao = ref(null)
const antesDe = ref(null)
const rascunho = ref(obterRascunhoMensagem(props.chamadoId))

let ativo = true
let controle = null

const ocupado = computed(() => carregando.value || rascunho.value.enviando)
const bloqueado = computed(() => ocupado.value || Boolean(rascunho.value.envio))

function endereco(cursor = null) {
  const parametros = new URLSearchParams({
    meus: String(props.visao === 'meus'),
  })

  if (cursor !== null) parametros.set('antesDe', String(cursor))

  return (
    '/api/chamados/' + encodeURIComponent(props.chamadoId) + '/mensagens?' + parametros.toString()
  )
}

function mensagemValida(mensagem) {
  return (
    mensagem &&
    Number.isSafeInteger(mensagem.id) &&
    mensagem.id > 0 &&
    typeof mensagem.conteudo === 'string' &&
    typeof mensagem.autorNome === 'string' &&
    typeof mensagem.minhaMensagem === 'boolean' &&
    typeof mensagem.dataEnvio === 'string' &&
    Number.isFinite(Date.parse(mensagem.dataEnvio))
  )
}

async function carregar(anteriores = false) {
  controle?.abort()

  const atual = new AbortController()
  controle = atual

  const cursor = anteriores ? antesDe.value : null
  const altura = lista.value?.scrollHeight ?? 0
  const topo = lista.value?.scrollTop ?? 0

  carregando.value = true
  erro.value = ''

  try {
    const resposta = await requisitarApi(endereco(cursor), {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (atual.signal.aborted) return

    if (!resposta.ok) {
      if (resposta.status === 403 || resposta.status === 404) {
        mensagens.value = []
        carregado.value = false
      }

      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (atual.signal.aborted) return

    if (
      !Array.isArray(dados.mensagens) ||
      !dados.mensagens.every(mensagemValida) ||
      typeof dados.podeEnviar !== 'boolean' ||
      typeof dados.temAnteriores !== 'boolean' ||
      ![1, 2, 3, 4, 5].includes(dados.situacao) ||
      (dados.temAnteriores &&
        (!Number.isSafeInteger(dados.proximoAntesDe) || dados.proximoAntesDe <= 0))
    ) {
      throw new Error('Resposta de conversa inválida.')
    }

    const itens = anteriores ? [...dados.mensagens, ...mensagens.value] : dados.mensagens

    mensagens.value = [...new Map(itens.map((item) => [item.id, item])).values()].sort(
      (a, b) => a.id - b.id,
    )

    antesDe.value = dados.temAnteriores ? dados.proximoAntesDe : null
    podeEnviar.value = dados.podeEnviar
    situacao.value = dados.situacao
    carregado.value = true

    await nextTick()

    if (!atual.signal.aborted && lista.value) {
      lista.value.scrollTop = anteriores
        ? topo + lista.value.scrollHeight - altura
        : lista.value.scrollHeight
    }
  } catch (falha) {
    if (atual.signal.aborted) return

    podeEnviar.value = false

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar a conversa. Clique em Atualizar para tentar novamente.'

    console.error('Erro ao consultar conversa:', falha)
  } finally {
    if (!atual.signal.aborted) carregando.value = false
  }
}

async function enviar() {
  const estado = rascunho.value

  if (ocupado.value || (!podeEnviar.value && !estado.envio)) return

  const conteudo = estado.envio?.conteudo ?? estado.texto.trim()

  if (!conteudo || conteudo.length > 4000) return

  const url = endereco()
  const email = usuarioAtual.value?.email

  estado.enviando = true
  estado.erro = ''

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
    })

    if (!respostaToken.ok) throw new Error('Falha ao preparar o envio.')

    const dadosToken = await respostaToken.json()

    if (!dadosToken.token) throw new Error('Token CSRF não retornado.')

    if (!ativo || estado !== rascunho.value || email !== usuarioAtual.value?.email) return

    estado.envio ??= {
      conteudo,
      idEnvio: crypto.randomUUID(),
    }

    const resposta = await requisitarApi(url, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-CSRF-TOKEN': dadosToken.token,
      },
      body: JSON.stringify(estado.envio),
    })

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)

      if ([400, 403, 404, 409].includes(resposta.status)) {
        estado.envio = null
      }

      estado.erro = problema?.mensagem ?? 'Não foi possível enviar a mensagem. Tente novamente.'

      return
    }

    const mensagem = await resposta.json()

    if (!mensagemValida(mensagem)) {
      throw new Error('Confirmação de envio inválida.')
    }

    estado.texto = ''
    estado.envio = null
  } catch (falha) {
    if (falha instanceof SessaoExpiradaError) {
      if (ativo && email === usuarioAtual.value?.email) {
        await router.replace({ name: 'login' })
      }
      return
    }

    estado.erro = estado.envio
      ? 'Não foi possível confirmar o envio. Clique em Confirmar envio para conferir sem duplicar a mensagem.'
      : 'Não foi possível preparar o envio. Seu texto foi preservado; tente novamente.'

    console.error('Erro ao enviar mensagem:', falha)
  } finally {
    estado.enviando = false
  }
}

watch(
  [() => props.chamadoId, () => props.visao, () => usuarioAtual.value?.email],
  () => {
    mensagens.value = []
    carregado.value = false
    podeEnviar.value = false
    situacao.value = null
    antesDe.value = null
    rascunho.value = obterRascunhoMensagem(props.chamadoId)
    carregar()
  },
  { immediate: true },
)

watch([rascunho, () => rascunho.value.enviando], ([estado, agora], [anterior, antes]) => {
  if (estado === anterior && antes && !agora && ativo) carregar()
})

onBeforeUnmount(() => {
  ativo = false
  controle?.abort()
})
</script>

<template>
  <section
    :aria-labelledby="tituloId"
    :class="
      emAba
        ? []
        : [
            'hd:mt-6',
            'hd:border-0',
            'hd:border-t',
            'hd:border-solid',
            'hd:border-slate-200',
            'hd:pt-6',
          ]
    "
  >
    <div
      class="hd:flex hd:items-center hd:gap-3"
      :class="emAba ? 'hd:justify-end' : 'hd:justify-between'"
    >
      <h2
        :id="tituloId"
        :class="{ 'hd:sr-only': emAba }"
        class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo"
      >
        Conversa
      </h2>

      <button type="button" :disabled="ocupado" class="botao-atualizar" @click="carregar()">
        <RefreshCw :size="16" :class="{ 'hd:animate-spin': carregando }" aria-hidden="true" />
        Atualizar
      </button>
    </div>

    <p v-if="carregando" role="status" class="hd:mt-4 hd:text-sm hd:text-slate-500">
      Carregando mensagens...
    </p>

    <p v-if="erro" role="alert" class="hd:mt-4 hd:text-sm hd:text-red-700">
      {{ erro }}
    </p>

    <div
      v-if="carregado"
      ref="lista"
      role="region"
      tabindex="0"
      :aria-labelledby="tituloId"
      class="lista-conversa hd:mt-4"
    >
      <button
        v-if="antesDe !== null"
        type="button"
        :disabled="ocupado"
        class="botao-atualizar hd:mb-4"
        @click="carregar(true)"
      >
        Carregar mensagens anteriores
      </button>

      <p v-if="mensagens.length === 0" class="hd:m-0 hd:py-3 hd:text-sm hd:text-slate-500">
        Ainda não há mensagens neste chamado.
      </p>

      <ol v-else role="list" class="hd:m-0 hd:list-none hd:space-y-4 hd:p-0">
        <li v-for="mensagem in mensagens" :key="mensagem.id" class="mensagem-conversa">
          <span :style="corAvatar(mensagem.autorNome)" class="avatar-conversa" aria-hidden="true">
            {{ obterIniciais(mensagem.autorNome) }}
          </span>

          <div class="balao" :class="{ proprio: mensagem.minhaMensagem }">
            <p class="autor-mensagem">
              {{ mensagem.autorNome || 'Usuário' }}

              <span v-if="mensagem.minhaMensagem" class="hd:ml-1 hd:font-normal hd:text-marca">
                (você)
              </span>
            </p>

            <p class="conteudo hd:mb-0 hd:mt-2 hd:text-sm hd:leading-6 hd:text-slate-700">
              {{ mensagem.conteudo }}
            </p>

            <time
              :datetime="mensagem.dataEnvio"
              class="hd:mt-2 hd:block hd:text-xs hd:text-slate-500"
            >
              {{ formatarData(mensagem.dataEnvio) }}
            </time>
          </div>
        </li>
      </ol>
    </div>

    <p v-if="rascunho.erro" role="alert" class="hd:mt-4 hd:text-sm hd:text-red-700">
      {{ rascunho.erro }}
    </p>

    <form
      v-if="carregado && (podeEnviar || rascunho.envio)"
      class="compositor-conversa"
      @submit.prevent="enviar"
    >
      <label :for="campoId" class="hd:mb-2 hd:block hd:text-sm hd:font-semibold hd:text-titulo">
        Sua mensagem
      </label>

      <textarea
        :id="campoId"
        v-model="rascunho.texto"
        :disabled="bloqueado"
        maxlength="4000"
        rows="3"
        placeholder="Escreva uma mensagem para acompanhar o atendimento..."
        class="campo-mensagem"
      />

      <div class="hd:mt-2 hd:flex hd:items-center hd:justify-between hd:gap-3">
        <span class="hd:text-xs hd:text-slate-500"> {{ rascunho.texto.length }}/4000 </span>

        <button type="submit" :disabled="ocupado || !rascunho.texto.trim()" class="botao-enviar">
          <LoaderCircle
            v-if="rascunho.enviando"
            :size="17"
            class="hd:animate-spin"
            aria-hidden="true"
          />
          <Send v-else :size="17" aria-hidden="true" />

          {{
            rascunho.enviando
              ? 'Enviando...'
              : rascunho.envio
                ? 'Confirmar envio'
                : 'Enviar mensagem'
          }}
        </button>
      </div>
    </form>

    <p
      v-else-if="carregado && !carregando && !erro"
      class="hd:mb-0 hd:mt-4 hd:text-sm hd:text-slate-500"
    >
      {{
        situacao === 5
          ? 'Chamado fechado. A conversa está disponível somente para leitura.'
          : 'Somente o solicitante e o responsável podem enviar mensagens.'
      }}
    </p>
  </section>
</template>

<style scoped>
.lista-conversa {
  max-height: 320px;
  overflow-y: auto;
  overscroll-behavior-y: contain;
  scrollbar-gutter: stable;
  padding: 4px 12px 4px 0;
}

.mensagem-conversa {
  position: relative;
  display: flex;
  align-items: flex-start;
  gap: 12px;
}

.mensagem-conversa:not(:last-child)::after {
  content: '';
  position: absolute;
  left: 17px;
  top: 42px;
  bottom: -10px;
  width: 2px;
  background: #e2e8f0;
  pointer-events: none;
}

.avatar-conversa {
  display: flex;
  flex: 0 0 36px;
  width: 36px;
  height: 36px;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  font-size: 12px;
  font-weight: 700;
}

.balao {
  flex: 1;
  min-width: 0;
  border: 1px solid #dbe3ef;
  border-radius: 10px;
  background: white;
  padding: 10px 14px;
  box-shadow: 0 1px 2px rgb(15 23 42 / 3%);
}

.balao.proprio {
  background: #eff6ff;
  border-color: #bfdbfe;
}

.autor-mensagem {
  margin: 0;
  font-size: 14px;
  font-weight: 600;
  color: #0f172a;
  overflow-wrap: anywhere;
}

.conteudo {
  white-space: pre-wrap;
  overflow-wrap: anywhere;
  margin-top: 6px;
}

.compositor-conversa {
  margin-top: 16px;
  padding: 14px;
  border: 1px solid #c7d7f4;
  border-radius: 12px;
  background: #f8fbff;
}

.compositor-conversa label {
  color: #1e40af;
}

.campo-mensagem {
  display: block;
  box-sizing: border-box;
  width: 100%;
  resize: vertical;
  min-height: 76px;
  max-height: 180px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 10px 12px;
  font: inherit;
  font-size: 14px;
  line-height: 1.5;
  color: #334155;
  background: white;
}

.campo-mensagem:focus-visible {
  outline: 2px solid #2563eb;
  outline-offset: 2px;
}

.botao-atualizar,
.botao-enviar {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  cursor: pointer;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 8px 12px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  color: #334155;
  background: white;
}

.botao-atualizar:hover:not(:disabled) {
  background: #f8fafc;
}

.botao-enviar {
  background: #005cff;
  border-color: #005cff;
  color: white;
}

.botao-enviar:hover:not(:disabled) {
  background: #004bd1;
}

button:disabled,
textarea:disabled {
  cursor: not-allowed;
  opacity: 0.6;
}
</style>
