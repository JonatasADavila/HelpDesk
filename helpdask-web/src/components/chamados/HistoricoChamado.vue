<script setup>
import { ref, useId, watch } from 'vue'
import { useRouter } from 'vue-router'
import { ArrowRight, CirclePlus, Flag, History, LoaderCircle, RefreshCw, UserCheck } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { formatarData } from '../../utils/formatarData'
import { nomeSituacao } from '../../utils/situacaoChamado'

const props = defineProps({
  chamadoId: { type: Number, required: true },
  visao: { type: String, required: true },
  emAba: { type: Boolean, default: false },
})

const router = useRouter()
const tituloId = useId()
const eventos = ref([])
const carregando = ref(false)
const erro = ref('')
const tentativa = ref(0)
const coresSituacao = {
  1: 'hd:bg-indigo-100 hd:text-indigo-800',
  2: 'hd:bg-blue-100 hd:text-blue-700',
  3: 'hd:bg-amber-100 hd:text-amber-800',
  4: 'hd:bg-emerald-100 hd:text-emerald-800',
  5: 'hd:bg-slate-200 hd:text-slate-700',
}

const tiposEvento = {
  1: { rotulo: 'Chamado aberto', icone: CirclePlus },
  2: { rotulo: 'Chamado atribuído', icone: UserCheck },
  3: { rotulo: 'Situação alterada', icone: History },
  4: { rotulo: 'Classificação alterada', icone: Flag },
}

const eventoPadrao = { rotulo: 'Chamado atualizado', icone: History }
const campos = [
  { chave: 'categoriaId', rotulo: 'Categoria' },
  { chave: 'impacto', rotulo: 'Impacto', nomes: { 1: 'Baixo', 2: 'Médio', 3: 'Alto' } },
  { chave: 'urgencia', rotulo: 'Urgência', nomes: { 1: 'Baixa', 2: 'Média', 3: 'Alta' } },
  { chave: 'prioridade', rotulo: 'Prioridade', nomes: { 1: 'Baixa', 2: 'Média', 3: 'Alta', 4: 'Crítica' } },
]

function nomeClassificacao(campo, dados) {
  if (campo.chave === 'categoriaId') return dados.categoriaNome || 'Sem categoria'
  return campo.nomes[dados[campo.chave]] ?? 'A classificar'
}

const coresNiveis = {
  1: 'selo-baixo',
  2: 'selo-medio',
  3: 'selo-alto',
}

const coresPrioridade = {
  1: 'hd:bg-emerald-50 hd:text-emerald-700',
  2: 'hd:bg-amber-50 hd:text-amber-800',
  3: 'hd:bg-orange-50 hd:text-orange-800',
  4: 'hd:bg-rose-50 hd:text-rose-700',
}

function corClassificacao(campo, dados) {
  const neutra = 'hd:bg-slate-100 hd:text-slate-600'
  if (campo.chave === 'categoriaId') {
    return dados.categoriaId == null ? neutra : 'selo-categoria'
  }
  const cores = campo.chave === 'prioridade' ? coresPrioridade : coresNiveis
  return cores[dados[campo.chave]] ?? neutra
}

function obterMudancas(classificacao) {
  if (!classificacao?.anterior || !classificacao?.nova) return []

  const { anterior, nova } = classificacao
  return campos
    .filter(campo => anterior[campo.chave] !== nova[campo.chave])
    .map(campo => ({
      rotulo: campo.rotulo,
      anterior: nomeClassificacao(campo, anterior),
      novo: nomeClassificacao(campo, nova),
      corAnterior: corClassificacao(campo, anterior),
      corNova: corClassificacao(campo, nova),
    }))
}

async function carregarHistorico(id, visao, sinal) {
  carregando.value = true
  erro.value = ''
  eventos.value = []

  try {
    const parametros = new URLSearchParams({
      meus: String(visao === 'meus'),
    })

    const resposta = await requisitarApi(
      '/api/chamados/' +
        encodeURIComponent(id) +
        '/historico?' +
        parametros.toString(),
      {
        cache: 'no-store',
        signal: sinal,
      },
    )

    if (sinal.aborted) return

    if (!resposta.ok) {
      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (sinal.aborted) return

    if (!Array.isArray(dados)) {
      throw new Error('Resposta de histórico inválida.')
    }

    eventos.value = dados
  } catch (falha) {
    if (sinal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar o histórico deste chamado.'
    console.error('Erro ao consultar histórico:', falha)
  } finally {
    if (!sinal.aborted) {
      carregando.value = false
    }
  }
}

watch(
  [() => props.chamadoId, () => props.visao, tentativa],
  ([id, visao], anterior, aoLimpar) => {
    const controle = new AbortController()

    aoLimpar(() => controle.abort())
    carregarHistorico(id, visao, controle.signal)
  },
  { immediate: true },
)
</script>

<template>
  <section
  :aria-labelledby="tituloId"
  :class="emAba ? [] : [
    'hd:mt-6',
    'hd:border-0',
    'hd:border-t',
    'hd:border-solid',
    'hd:border-slate-200',
    'hd:pt-6',
  ]"
>
    <h2
      :id="tituloId"
      :class="{ 'hd:sr-only': emAba }"
      class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo"
    >
      Histórico
    </h2>

    <p
      v-if="carregando"
      role="status"
      class="hd:mb-0 hd:mt-4 hd:flex hd:items-center hd:gap-2 hd:text-sm hd:text-slate-500"
    >
      <LoaderCircle
        :size="17"
        class="hd:animate-spin"
        aria-hidden="true"
      />
      Carregando histórico...
    </p>

    <div v-else-if="erro" class="hd:mt-4">
      <p role="alert" class="hd:m-0 hd:text-sm hd:text-red-700">
        {{ erro }}
      </p>

      <button
        type="button"
        class="hd:mt-3 hd:inline-flex hd:cursor-pointer hd:items-center hd:gap-2 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:text-slate-700 hd:hover:bg-slate-50"
        @click="tentativa++"
      >
        <RefreshCw :size="16" aria-hidden="true" />
        Tentar novamente
      </button>
    </div>

    <p
      v-else-if="eventos.length === 0"
      class="hd:mb-0 hd:mt-4 hd:text-sm hd:text-slate-500"
    >
      Ainda não há eventos registrados para este chamado.
    </p>

    <ol
      v-else
      role="list"
      tabindex="0"
      :aria-labelledby="tituloId"
      class="hd:my-4 hd:max-h-96 hd:list-none hd:space-y-3 hd:overflow-auto hd:overscroll-contain hd:pl-0 hd:pr-2"
    >
      <li v-for="evento in eventos" :key="evento.id" class="evento">
        <span class="icone" :class="{ classificacao: Number(evento.tipo) === 4 }" aria-hidden="true">
          <component :is="(tiposEvento[evento.tipo] ?? eventoPadrao).icone" :size="17" />
        </span>

        <div class="hd:min-w-0 hd:rounded-lg hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:px-3 hd:py-2 hd:text-sm">
          <header class="hd:flex hd:flex-wrap hd:justify-between hd:gap-x-3">
            <strong>{{ (tiposEvento[evento.tipo] ?? eventoPadrao).rotulo }}</strong>
            <time :datetime="evento.dataRegistro" class="hd:text-xs hd:text-slate-600">
              {{ formatarData(evento.dataRegistro) }}
            </time>
          </header>
          <p class="hd:mt-1 hd:mb-0 hd:text-xs hd:text-slate-600">{{ evento.autorNome || 'Usuário' }}</p>

          <div v-if="Number(evento.tipo) === 3" class="mudanca hd:mt-2">
            <span class="selo" :class="coresSituacao[evento.situacaoAnterior]">
              <span class="hd:sr-only">De </span>{{ nomeSituacao(evento.situacaoAnterior) }}
            </span>
            <ArrowRight :size="15" aria-hidden="true" />
            <span class="selo" :class="coresSituacao[evento.novaSituacao]">
              <span class="hd:sr-only">para </span>{{ nomeSituacao(evento.novaSituacao) }}
            </span>
          </div>

          <dl v-if="evento.dadosClassificacao" class="hd:mt-2 hd:mb-0 hd:space-y-2">
            <div v-for="mudanca in obterMudancas(evento.dadosClassificacao)" :key="mudanca.rotulo">
              <dt class="hd:mb-1 hd:text-xs hd:font-semibold hd:text-slate-700">{{ mudanca.rotulo }}</dt>
              <dd class="mudanca hd:m-0">
                <span class="selo" :class="mudanca.corAnterior"><span class="hd:sr-only">De </span>{{ mudanca.anterior }}</span>
                <ArrowRight :size="15" aria-hidden="true" />
                <span class="selo" :class="mudanca.corNova"><span class="hd:sr-only">para </span>{{ mudanca.novo }}</span>
              </dd>
            </div>
          </dl>
        </div>
      </li>
    </ol>
  </section>
</template>

<style scoped>
.evento {
  position: relative;
  display: grid;
  grid-template-columns: 32px minmax(0, 1fr);
  gap: 12px;
  overflow-wrap: anywhere;
}

.evento:not(:last-child)::before {
  position: absolute;
  top: 32px;
  bottom: -12px;
  left: 15px;
  width: 2px;
  background: #dbeafe;
  content: '';
}

.icone {
  display: grid;
  width: 32px;
  height: 32px;
  place-items: center;
  border-radius: 50%;
  color: #1d4ed8;
  background: #dbeafe;
}

.icone.classificacao {
  color: #6d28d9;
  background: #ede9fe;
}

.mudanca {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px 8px;
}

.selo {
  padding: 3px 7px;
  border-radius: 6px;
  font-size: 12px;
  font-weight: 600;
}

.selo-categoria {
  background-color: #e0e7ff;
  color: #3730a3;
}

.selo-baixo {
  background-color: #dcfce7;
  color: #166534;
}

.selo-medio {
  background-color: #fef3c7;
  color: #92400e;
}

.selo-alto {
  background-color: #ffedd5;
  color: #9a3412;
}
</style>
