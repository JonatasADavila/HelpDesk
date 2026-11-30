<script setup>
import { computed, markRaw, nextTick, onBeforeUnmount, onMounted, ref, useId, watch } from 'vue'
import { useRouter } from 'vue-router'
import { LoaderCircle, Lock, MessageSquare, Paperclip, RefreshCw, Send, X } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { usuarioAtual } from '../../services/sessao'
import { obterRascunhoMensagem } from '../../services/rascunhosMensagem'
import { formatarData } from '../../utils/formatarData'
import { obterIniciais } from '../../utils/iniciais'
import { corAvatar } from '../../utils/corAvatar'
import { acompanharConversa } from '../../services/acompanharConversa'
import AnexosMensagem from './AnexosMensagem.vue'
import {
  FORMATOS_ACEITOS,
  anexosValidos,
  anexosConferem,
  formatarTamanhoArquivo,
  montarEnvioMensagem,
  nomeDoArquivo,
  validarArquivos,
  selecionarImagensColadas,
} from '../../utils/anexosMensagem'
import { acompanharLeitura} from '../../services/acompanharLeitura'

const props = defineProps({
  chamadoId: { type: Number, required: true },
  visao: { type: String, required: true },
  emAba: { type: Boolean, default: false },
  ativa: { type: Boolean, default: true },
})

const router = useRouter()
const tituloId = useId()
const campoId = useId()
const lista = ref(null)
const seletorArquivos = ref(null)
const mensagens = ref([])
const carregando = ref(false)
const carregado = ref(false)
const erro = ref('')
const atualizandoAutomaticamente = ref(false)
const temNovasMensagens = ref(false)
const estadoTempoReal = ref('conectando')

const rotulosTempoReal = {
  conectando: 'Conectando...',
  conectado: 'Atualização automática ativa',
  reconectando: 'Reconectando...',
  sincronizando: 'Sincronizando mensagens...',
  'sem-acesso': 'Atualização automática indisponível',
}

async function irParaFim() {
  await nextTick()

  if (lista.value) {
    lista.value.scrollTop = lista.value.scrollHeight
  }

  temNovasMensagens.value = false
  acompanhamentoLeitura?.solicitar()
}

const podeEnviar = ref(false)
const podeVerNotasInternas = ref(false)
const podeEnviarNotaInterna = ref(false)
const modoInterno = ref(false)
const situacao = ref(null)
const antesDe = ref(null)

const rascunhosDoChamado = ref({
  publica: obterRascunhoMensagem(props.chamadoId),
  interna: obterRascunhoMensagem(props.chamadoId, true),
})

const rascunho = computed(() =>
  modoInterno.value
    ? rascunhosDoChamado.value.interna
    : rascunhosDoChamado.value.publica,
)

let ativo = true
let controle = null
let acompanhamento = null
let acompanhamentoLeitura = null
let rolarAposEnvio = false

const ocupado = computed(() =>
  carregando.value ||
  rascunhosDoChamado.value.publica.enviando ||
  rascunhosDoChamado.value.interna.enviando,
)

const bloqueado = computed(() =>
  ocupado.value || Boolean(rascunho.value.envio),
)

const podeEnviarNoModo = computed(() =>
  modoInterno.value ? podeEnviarNotaInterna.value : podeEnviar.value,
)

const podeConfirmarPendente = computed(() =>
  Boolean(rascunho.value.envio) &&
  (!rascunho.value.envio.notaInterna || podeVerNotasInternas.value),
)

const mostrarFormulario = computed(() =>
  carregado.value && (podeEnviarNoModo.value || podeConfirmarPendente.value),
)

function estaNoFimDaConversa() {
  const elemento = lista.value

  return Boolean(
    elemento &&
    elemento.scrollHeight - elemento.scrollTop - elemento.clientHeight <= 2,
  )
}

function podeRegistrarLeitura() {
  return (
    ativo &&
    props.ativa &&
    !document.hidden &&
    carregado.value &&
    !ocupado.value &&
    !atualizandoAutomaticamente.value &&
    !erro.value &&
    estaNoFimDaConversa()
  )
}

function obterMarcadoresLeitura() {
  let ultimaMensagemPublicaId = 0
  let ultimaNotaInternaId = 0

  for (const mensagem of mensagens.value) {
    if (mensagem.notaInterna) {
      if (podeVerNotasInternas.value) {
        ultimaNotaInternaId = Math.max(
          ultimaNotaInternaId,
          mensagem.id,
        )
      }
    } else {
      ultimaMensagemPublicaId = Math.max(
        ultimaMensagemPublicaId,
        mensagem.id,
      )
    }
  }

  return {
    ultimaMensagemPublicaId,
    ultimaNotaInternaId,
  }
}

function aoRolarConversa() {
  if (podeRegistrarLeitura()) {
    temNovasMensagens.value = false
    acompanhamentoLeitura?.solicitar()
  }
}

function trocarModo(interna) {
  if (bloqueado.value || (interna && !podeEnviarNotaInterna.value)) return

  modoInterno.value = interna
}

function ajustarModo() {
  if (
    modoInterno.value &&
    (
      !podeVerNotasInternas.value ||
      (!podeEnviarNotaInterna.value && !rascunho.value.envio)
    )
  ) {
    modoInterno.value = false
  }
}

function endereco(cursor = null, comAnexos = false) {
  const parametros = new URLSearchParams({
    meus: String(props.visao === 'meus'),
  })

  if (cursor !== null) {
    parametros.set('antesDe', String(cursor))
  }

  return (
    '/api/chamados/' + encodeURIComponent(props.chamadoId) +
    '/mensagens' +
    (comAnexos ? '/com-anexos' : '') +
    '?' + parametros.toString()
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
    typeof mensagem.notaInterna === 'boolean' &&
    typeof mensagem.dataEnvio === 'string' &&
    Number.isFinite(Date.parse(mensagem.dataEnvio)) &&
    anexosValidos(mensagem.anexos)
  )
}

async function consultarPagina(cursor, sinal) {
  const resposta = await requisitarApi(endereco(cursor), {
    cache: 'no-store',
    signal: sinal,
  })

  if (!resposta.ok) {
    const falha = new Error(`Falha na consulta: HTTP ${resposta.status}`)
    falha.status = resposta.status
    throw falha
  }

  const dados = await resposta.json()

  if (
    !dados ||
    !Array.isArray(dados.mensagens) ||
    !dados.mensagens.every(mensagemValida) ||
    typeof dados.podeEnviar !== 'boolean' ||
    typeof dados.podeVerNotasInternas !== 'boolean' ||
    typeof dados.podeEnviarNotaInterna !== 'boolean' ||
    (!dados.podeVerNotasInternas &&
      (dados.podeEnviarNotaInterna ||
        dados.mensagens.some((item) => item.notaInterna))) ||
    typeof dados.temAnteriores !== 'boolean' ||
    ![1, 2, 3, 4, 5].includes(dados.situacao) ||
    (dados.temAnteriores &&
      (!Number.isSafeInteger(dados.proximoAntesDe) || dados.proximoAntesDe <= 0))
  ) {
    throw new Error('Resposta de conversa inválida.')
  }

  return dados
}

async function carregar(anteriores = false, automatica = false) {
  controle?.abort()
  const atual = new AbortController()
  controle = atual

  const tinhaLista = carregado.value
  const antigas = [...mensagens.value]
  const idsAntigos = new Set(antigas.map((item) => item.id))
  const viaNotas = podeVerNotasInternas.value
  const cursor = anteriores ? antesDe.value : null

  carregando.value = !automatica
  atualizandoAutomaticamente.value = automatica
  if (!automatica) erro.value = ''

  try {
    let dados = await consultarPagina(cursor, atual.signal)
    if (atual.signal.aborted) return null

    let recebidas = [...dados.mensagens]
    const mudouVisibilidade = viaNotas !== dados.podeVerNotasInternas

    if (automatica && antigas.length) {
      const limite = mudouVisibilidade ? antigas[0].id : antigas.at(-1).id

      while (
        dados.temAnteriores &&
        dados.mensagens.length &&
        dados.mensagens[0].id > limite
      ) {
        const primeiroId = dados.mensagens[0].id
        dados = await consultarPagina(dados.proximoAntesDe, atual.signal)
        if (atual.signal.aborted) return null

        if (dados.mensagens.length && dados.mensagens[0].id >= primeiroId) {
          throw new Error('Paginação da conversa inválida.')
        }

        recebidas = [...dados.mensagens, ...recebidas]
      }
    }

    const altura = lista.value?.scrollHeight ?? 0
    const topo = lista.value?.scrollTop ?? 0
    const janela = lista.value?.clientHeight ?? 0
    const pertoDoFim = altura - topo - janela <= 60
    const deveRolar = !automatica || !tinhaLista || rolarAposEnvio || pertoDoFim

    const itens = anteriores || (automatica && tinhaLista)
      ? [...antigas, ...recebidas]
      : recebidas

    mensagens.value = [...new Map(itens.map((item) => [item.id, item])).values()]
      .filter((item) => dados.podeVerNotasInternas || !item.notaInterna)
      .sort((a, b) => a.id - b.id)

    if (!automatica || !tinhaLista || mudouVisibilidade) {
      antesDe.value = dados.temAnteriores ? dados.proximoAntesDe : null
    }

    podeEnviar.value = dados.podeEnviar
    podeVerNotasInternas.value = dados.podeVerNotasInternas
    podeEnviarNotaInterna.value = dados.podeEnviarNotaInterna
    ajustarModo()
    situacao.value = dados.situacao
    carregado.value = true
    erro.value = ''

    if (
      automatica &&
      !deveRolar &&
      mensagens.value.some((item) => !idsAntigos.has(item.id))
    ) {
      temNovasMensagens.value = true
    }

    await nextTick()
    if (atual.signal.aborted) return null

    if (lista.value) {
      if (anteriores) {
        lista.value.scrollTop = topo + lista.value.scrollHeight - altura
      } else if (deveRolar) {
        lista.value.scrollTop = lista.value.scrollHeight
        temNovasMensagens.value = false
        rolarAposEnvio = false
      } else {
        lista.value.scrollTop = topo
      }
    }

    return true
  } catch (falha) {
    if (atual.signal.aborted) return null

    if (falha instanceof SessaoExpiradaError) {
      acompanhamento?.parar()
      await router.replace({ name: 'login' })
      return null
    }

    const semAcesso = falha.status === 403 || falha.status === 404

    if (semAcesso) {
      mensagens.value = []
      carregado.value = false
      podeVerNotasInternas.value = false
      acompanhamento?.parar()
    }

    if (semAcesso || !automatica) {
      podeEnviar.value = false
      podeEnviarNotaInterna.value = false
      ajustarModo()
    }

    erro.value = automatica
      ? 'Não foi possível atualizar as mensagens. Tentando novamente...'
      : 'Não foi possível carregar a conversa. Clique em Atualizar para tentar novamente.'

    console.error('Erro ao consultar conversa:', falha)
    return semAcesso ? null : false
  } finally {
    if (controle === atual) {
      carregando.value = false
      atualizandoAutomaticamente.value = false
    }
  }
}

const arrastandoArquivos = ref(false)
let niveisArraste = 0

function adicionarArquivos(selecionados) {
  if (bloqueado.value || selecionados.length === 0) return

  const escolhidos = selecionados.map((arquivo) => markRaw(arquivo))

  try {
    const arquivos = [...rascunho.value.arquivos, ...escolhidos]
    validarArquivos(arquivos)
    rascunho.value.arquivos = arquivos
    rascunho.value.erro = ''
  } catch (falha) {
    rascunho.value.erro = falha.message
  }
}

function selecionarArquivos(evento) {
  const selecionados = Array.from(evento.target.files ?? [])
  evento.target.value = ''
  adicionarArquivos(selecionados)
}

function entrarNaArea(evento) {
  if (bloqueado.value || !evento.dataTransfer?.types.includes('Files')) return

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
  if (bloqueado.value) return

  selecionarImagensColadas(evento, adicionarArquivos)
}

function removerArquivo(indice) {
  if (bloqueado.value) return

  rascunho.value.arquivos = rascunho.value.arquivos
    .filter((_, posicao) => posicao !== indice)

  rascunho.value.erro = ''
}

async function enviar() {
  const estado = rascunho.value

  if (
    ocupado.value ||
    (!podeEnviarNoModo.value && !podeConfirmarPendente.value)
  ) return

  const notaInterna = estado.envio?.notaInterna ?? modoInterno.value

  if (notaInterna && !podeVerNotasInternas.value) return

  const conteudo = estado.envio?.conteudo ?? estado.texto.trim()
  const arquivos = estado.envio?.arquivos ?? estado.arquivos

  if ((!conteudo && arquivos.length === 0) || conteudo.length > 4000) return

  const url = endereco(null, arquivos.length > 0)
  const email = usuarioAtual.value?.email

  estado.enviando = true
  estado.erro = ''

  try {
    if(!estado.envio) validarArquivos(arquivos)

    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
    })

    if (!respostaToken.ok) throw new Error('Falha ao preparar o envio.')

    const dadosToken = await respostaToken.json()

    if (!dadosToken.token) throw new Error('Token CSRF não retornado.')

    if (
      !ativo ||
      estado !== rascunho.value ||
      email !== usuarioAtual.value?.email
    ) return

    estado.envio ??= {
      conteudo,
      idEnvio: crypto.randomUUID(),
      notaInterna,
      arquivos: [...arquivos],
    }

    const envioHttp = montarEnvioMensagem(estado.envio)

    const resposta = await requisitarApi(url, {
      method: 'POST',
      headers: {
        ...envioHttp.headers,
        'X-CSRF-TOKEN': dadosToken.token,
      },
      body: envioHttp.body,
    })

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)

      if ([400, 403, 404, 409].includes(resposta.status)) {
        estado.envio = null
      }

      estado.erro =
        problema?.mensagem ??
        'Não foi possível enviar a mensagem. Tente novamente.'

      return
    }

    const mensagem = await resposta.json()

    if (
      !mensagemValida(mensagem) ||
      mensagem.notaInterna !== notaInterna ||
      mensagem.conteudo !== conteudo ||
      !mensagem.minhaMensagem ||
      !anexosConferem(mensagem.anexos, arquivos)
    ) {
      throw new Error('Confirmação de envio inválida.')
    }

    estado.texto = ''
    estado.arquivos = []
    estado.envio = null

    if (ativo && estado === rascunho.value) {
      rolarAposEnvio = true
    }
  } catch (falha) {
    if (falha instanceof SessaoExpiradaError) {
      if (ativo && email === usuarioAtual.value?.email) {
        await router.replace({ name: 'login' })
      }
      return
    }

    estado.erro = estado.envio
      ? 'Não foi possível confirmar o envio. Clique em Confirmar envio para conferir sem duplicar a mensagem.'
      : 'Não foi possível preparar o envio. Sua mensagem e os arquivos foram preservados; tente novamente.'

    console.error('Erro ao enviar mensagem:', falha)
  } finally {
    estado.enviando = false
  }
}

watch(
  [() => props.chamadoId, () => props.visao, () => usuarioAtual.value?.email],
  () => {
    acompanhamento?.parar()
    acompanhamentoLeitura?.parar()

    mensagens.value = []
    carregado.value = false
    podeEnviar.value = false
    podeVerNotasInternas.value = false
    podeEnviarNotaInterna.value = false
    modoInterno.value = false
    situacao.value = null
    antesDe.value = null
    temNovasMensagens.value = false
    rolarAposEnvio = false

    rascunhosDoChamado.value = {
      publica: obterRascunhoMensagem(props.chamadoId),
      interna: obterRascunhoMensagem(props.chamadoId, true),
    }

    acompanhamentoLeitura = acompanharLeitura({
      chamadoId: props.chamadoId,
      visao: props.visao,
      podeRegistrar: podeRegistrarLeitura,
      obterMarcadores: obterMarcadoresLeitura,
    })

    acompanhamento = acompanharConversa({
      chamadoId: props.chamadoId,
      visao: props.visao,

      atualizar: () => carregar(false, true),

      podeAtualizar: () =>
        props.ativa &&
        !document.hidden &&
        !ocupado.value &&
        !atualizandoAutomaticamente.value,

      aoEstado: (estado) => {
        estadoTempoReal.value = estado
      },
    })

    carregar()
  },
  { immediate: true },
)

watch(
  [
    rascunhosDoChamado,
    () => rascunhosDoChamado.value.publica.enviando,
    () => rascunhosDoChamado.value.interna.enviando,
  ],
  ([estado, publica, interna], [anterior, antesPublica, antesInterna]) => {
    if (
      estado === anterior &&
      ativo &&
      ((antesPublica && !publica) || (antesInterna && !interna))
    ) {
      acompanhamento?.solicitar()
    }
  },
)

watch(
  [ocupado, atualizandoAutomaticamente],
  () => {
    acompanhamento?.retomar()
    acompanhamentoLeitura?.solicitar()
  },
  { flush: 'post' },
)

watch(
  () => props.ativa,
  (ativa) => {
    if (ativa) acompanhamento?.solicitar()
  },
  { flush: 'post' },
)

function aoMudarVisibilidade() {
  if (!document.hidden) {
    acompanhamento?.solicitar()
  }
}

onMounted(() => {
  document.addEventListener('visibilitychange', aoMudarVisibilidade)
})

onBeforeUnmount(() => {
  ativo = false
  controle?.abort()
  acompanhamento?.parar()
  acompanhamentoLeitura?.parar()

  document.removeEventListener('visibilitychange', aoMudarVisibilidade)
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

      <span
        role="status"
        class="hd:mr-auto hd:text-xs hd:text-slate-500"
      >
        {{ rotulosTempoReal[estadoTempoReal]}}
      </span>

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
      @scroll.passive="aoRolarConversa"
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

          <div
            class="balao"
            :class="{
              proprio: mensagem.minhaMensagem,
              interna: mensagem.notaInterna,
            }"
          >
            <div class="cabecalho-mensagem">
              <p class="autor-mensagem">
                {{ mensagem.autorNome || 'Usuário' }}

                <span
                  v-if="mensagem.minhaMensagem"
                  class="hd:ml-1 hd:font-normal hd:text-marca"
                >
                  (você)
                </span>
              </p>

              <span v-if="mensagem.notaInterna" class="etiqueta-interna">
                <Lock :size="13" aria-hidden="true" />
                Nota interna
              </span>
            </div>

            <p
               v-if="mensagem.conteudo"
               class="conteudo hd:mb-0 hd:mt-2 hd:text-sm hd:leading-6 hd:text-slate-700">
              {{ mensagem.conteudo }}
            </p>

            <AnexosMensagem
              :chamado-id="chamadoId"
              :visao="visao"
              :anexos="mensagem.anexos"
            />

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

    <button
      v-if="temNovasMensagens"
      type="button"
      class="botao-atualizar hd:mt-3"
      @click="irParaFim"
    >
      Novas mensagens - ir para o fim
    </button>

    <p v-if="rascunho.erro" role="alert" class="hd:mt-4 hd:text-sm hd:text-red-700">
      {{ rascunho.erro }}
    </p>

    <form
      v-if="mostrarFormulario"
      class="compositor-conversa"
      :class="{ 'modo-interno': modoInterno }"
      @paste="colarArquivos"
      @submit.prevent="enviar"
    >
      <div
        role="group"
        aria-label="Tipo de mensagem"
        class="tipos-mensagem"
      >
        <button
          type="button"
          :aria-pressed="!modoInterno"
          :disabled="bloqueado"
          :class="{ selecionado: !modoInterno }"
          @click="trocarModo(false)"
        >
          <MessageSquare :size="17" aria-hidden="true" />
          Responder ao usuário
        </button>

        <button
          v-if="podeEnviarNotaInterna || modoInterno"
          type="button"
          :aria-pressed="modoInterno"
          :disabled="bloqueado"
          :class="{ selecionado: modoInterno }"
          @click="trocarModo(true)"
        >
          <Lock :size="17" aria-hidden="true" />
          Nota interna
        </button>
      </div>

      <label :for="campoId" class="hd:sr-only">
        {{ modoInterno ? 'Sua nota interna' : 'Sua resposta pública' }}
      </label>

      <textarea
        :id="campoId"
        v-model="rascunho.texto"
        :disabled="bloqueado"
        maxlength="4000"
        rows="3"
        :placeholder="
          modoInterno
            ? 'Escreva uma nota para a equipe de TI...'
            : 'Escreva uma resposta para acompanhar o atendimento...'
        "
        class="campo-mensagem"
      />

      <div class="selecao-anexos">
        <input
          ref="seletorArquivos"
          type="file"
          multiple
          :accept="FORMATOS_ACEITOS"
          :disabled="bloqueado"
          hidden
          @change="selecionarArquivos"
        />

        <div
          class="hd:flex hd:flex-wrap hd:items-center hd:gap-x-3 hd:gap-y-2 hd:rounded-xl hd:border hd:border-dashed hd:p-3"
          :class="{
            'hd:border-orange-500 hd:bg-orange-50': arrastandoArquivos && !bloqueado && modoInterno,
            'hd:border-blue-500 hd:bg-blue-50': arrastandoArquivos && !bloqueado && !modoInterno,
            'hd:border-slate-300 hd:bg-white': !arrastandoArquivos || bloqueado,
          }"
          @dragenter="entrarNaArea"
          @dragover.prevent
          @dragleave="sairDaArea"
          @drop.prevent="soltarArquivos"
        >
          <button
            type="button"
            class="botao-atualizar"
            :disabled="bloqueado"
            aria-describedby="formatos-anexos-conversa"
            @click="seletorArquivos?.click()"
          >
            <Paperclip :size="16" aria-hidden="true" />
            Anexar arquivos
          </button>

          <p id="formatos-anexos-conversa" class="hd:m-0 hd:text-xs hd:text-slate-600">
            Arraste arquivos para cá, clique em Anexar arquivos ou cole um print com Ctrl + V.
            Até 3 arquivos de 10 MB cada. PNG, JPG, JPEG, PDF, TXT (UTF-8), MP4 ou EXE.
          </p>
        </div>

        <ul
          v-if="rascunho.arquivos.length"
          class="arquivos-selecionados"
          aria-label="Arquivos selecionados para envio"
        >
          <li
            v-for="(arquivo, indice) in rascunho.arquivos"
            :key="indice"
          >
            <Paperclip :size="16" aria-hidden="true" />

            <span>
              {{ nomeDoArquivo(arquivo) }}
              <small>{{ formatarTamanhoArquivo(arquivo.size) }}</small>
            </span>

            <button
              type="button"
              :disabled="bloqueado"
              :aria-label="'Remover ' + nomeDoArquivo(arquivo)"
              @click="removerArquivo(indice)"
            >
              <X :size="16" aria-hidden="true" />
            </button>
          </li>
        </ul>
      </div>

      <div class="hd:mt-2 hd:flex hd:items-center hd:justify-between hd:gap-3">
        <div class="visibilidade-mensagem">
          <span class="aviso-visibilidade">
            <Lock v-if="modoInterno" :size="14" aria-hidden="true" />

            {{
              modoInterno
                ? 'Visível apenas para a equipe de TI'
                : 'Visível para o solicitante e a equipe de TI'
            }}
          </span>

          <span class="hd:text-xs hd:text-slate-500">
            {{ rascunho.texto.length }}/4000
          </span>
        </div>

        <button
          type="submit"
          :disabled="ocupado || (!rascunho.texto.trim() && rascunho.arquivos.length === 0)"
          class="botao-enviar"
        >
          <LoaderCircle
            v-if="rascunho.enviando"
            :size="17"
            class="hd:animate-spin"
            aria-hidden="true"
          />
          <Lock v-else-if="modoInterno" :size="17" aria-hidden="true" />
          <Send v-else :size="17" aria-hidden="true" />

          {{
            rascunho.enviando
              ? 'Enviando...'
              : rascunho.envio
                ? 'Confirmar envio'
                : modoInterno
                  ? 'Salvar nota interna'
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

.balao.interna {
  background: #fffbeb;
  border-color: #fcd34d;
}

.cabecalho-mensagem {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.etiqueta-interna {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border-radius: 999px;
  padding: 3px 8px;
  background: #fef3c7;
  color: #92400e;
  font-size: 11px;
  font-weight: 600;
}

.tipos-mensagem {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin-bottom: 12px;
  border-bottom: 1px solid #dbe3ef;
}

.tipos-mensagem button {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 0;
  border-bottom: 3px solid transparent;
  padding: 8px 6px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.tipos-mensagem button.selecionado {
  border-bottom-color: #005cff;
  color: #1e40af;
}

.compositor-conversa.modo-interno {
  background: #fffbeb;
  border-color: #fcd34d;
}

.modo-interno .tipos-mensagem {
  border-bottom-color: #fde68a;
}

.modo-interno .tipos-mensagem button.selecionado {
  color: #92400e;
  border-bottom-color: #d97706;
}

.modo-interno .botao-enviar {
  background: #f59e0b;
  border-color: #f59e0b;
  color: #451a03;
}

.modo-interno .botao-enviar:hover:not(:disabled) {
  background: #d97706;
}

.visibilidade-mensagem {
  display: flex;
  flex-direction: column;
  gap: 4px;
}

.aviso-visibilidade {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-size: 11px;
  color: #475569;
}

.modo-interno .aviso-visibilidade {
  color: #92400e;
}

.selecao-anexos {
  margin-top: 12px;
}

.limite-arquivos {
  margin: 8px 0 0;
  font-size: 12px;
  line-height: 1.5;
  color: #64748b;
}

.arquivos-selecionados {
  display: grid;
  gap: 8px;
  margin: 10px 0 0;
  padding: 0;
  list-style: none;
}

.arquivos-selecionados li {
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 8px 10px;
  border: 1px solid #dbe3ef;
  border-radius: 8px;
  background: white;
  color: #334155;
}

.arquivos-selecionados li > span {
  flex: 1;
  min-width: 0;
  font-size: 13px;
  overflow-wrap: anywhere;
}

.arquivos-selecionados small {
  display: block;
  margin-top: 2px;
  color: #64748b;
  font-size: 12px;
}

.arquivos-selecionados button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 1px solid #dbe3ef;
  border-radius: 6px;
  padding: 4px;
  background: white;
  color: #64748b;
  cursor: pointer;
}

.arquivos-selecionados button:hover:not(:disabled) {
  color: #b91c1c;
  background: #fef2f2;
}
</style>
