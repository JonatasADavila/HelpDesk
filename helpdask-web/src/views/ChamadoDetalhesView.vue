<script setup>
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { RouterLink, onBeforeRouteLeave, onBeforeRouteUpdate, useRoute, useRouter } from 'vue-router'
import AvisoPrioridadeChamado from '../components/chamados/AvisoPrioridadeChamado.vue'
import {
  AlertCircle,
  ArrowLeft,
  Building2,
  CalendarDays,
  Flag,
  LoaderCircle,
  RefreshCw,
  Ticket,
  UserRound,
} from 'lucide-vue-next'
import { formatarData } from '../utils/formatarData'
import { obterIniciais } from '../utils/iniciais'
import { corAvatar } from '../utils/corAvatar'
import { requisitarApi, SessaoExpiradaError } from '../services/api'
import { podeConsultarContas, resolverVisaoChamados } from '../services/permissoes'
import AtribuirChamado from '../components/chamados/AtribuirChamado.vue'
import AlterarSituacaoChamado from '../components/chamados/AlterarSituacaoChamado.vue'
import AtividadeChamado from '../components/chamados/AtividadeChamado.vue'
import AnexosMensagem from '../components/chamados/AnexosMensagem.vue'
import ClassificacaoChamado from '../components/chamados/ClassificacaoChamado.vue'

const rota = useRoute()
const router = useRouter()

const chamado = ref(null)
const carregando = ref(false)
const erro = ref('')
const naoEncontrado = ref(false)
const tentativa = ref(0)
const erroAtribuicao = ref('')
const alterandoChamado = ref(false)

const prioridadePendente = computed(() =>
  chamado.value?.souResponsavel === true &&
  chamado.value.prioridade == null &&
  Number(chamado.value.situacao) !== 5,
)

const avisoDeSaida = ref(false)
let decisaoPendente = null

function confirmarSaida() {
  if (!prioridadePendente.value) return true

  if (!decisaoPendente) {
    let concluir
    const resposta = new Promise(resolve => { concluir = resolve })
    decisaoPendente = { resposta, concluir }
    avisoDeSaida.value = true
  }

  return decisaoPendente.resposta
}

function concluirAviso(podeSair) {
  const decisao = decisaoPendente
  decisaoPendente = null
  avisoDeSaida.value = false
  decisao?.concluir(podeSair)
}

onBeforeRouteLeave((destino) =>
  destino.name === 'login' ? true : confirmarSaida(),
)

onBeforeRouteUpdate((destino, origem) =>
  destino.params.id === origem.params.id ? true : confirmarSaida(),
)

function avisarAoFechar(evento) {
  evento.preventDefault()
  evento.returnValue = true
}

watch(prioridadePendente, (pendente, _anterior, limpar) => {
  if (!pendente) return

  window.addEventListener('beforeunload', avisarAoFechar)
  limpar(() => window.removeEventListener('beforeunload', avisarAoFechar))
})

onBeforeUnmount(() => concluirAviso(false))
const visaoAtual = computed(() =>
  resolverVisaoChamados(rota.query.visao),
)

const origemConta = computed(() =>
  podeConsultarContas.value && typeof rota.query.origemConta === 'string'
    ? rota.query.origemConta
    : '',
)

const destinoLista = computed(() =>
  origemConta.value
    ? { name: 'conta-detalhes', params: { id: origemConta.value } }
    : { name: 'chamados', query: { visao: visaoAtual.value } },
)

const rotuloNumero = computed(() =>
  visaoAtual.value === 'meus' ? 'Nº pessoal' : 'Protocolo',
)

const prioridades = {
  1: {
    texto: 'Baixa',
    classe: 'hd:bg-emerald-50 hd:text-emerald-700',
  },
  2: {
    texto: 'Média',
    classe: 'hd:bg-amber-50 hd:text-amber-800',
  },
  3: {
    texto: 'Alta',
    classe: 'hd:bg-orange-50 hd:text-orange-800',
  },
  4: {
    texto: 'Crítica',
    classe: 'hd:bg-rose-50 hd:text-rose-700',
  },
}

const prioridade = computed(() =>
  prioridades[chamado.value?.prioridade] ?? {
    texto: chamado.value?.prioridade == null
      ? 'A classificar'
      : 'Não reconhecida',
    classe: 'hd:bg-slate-100 hd:text-slate-600',
  },
)

const coresSituacao = {
  1: 'hd:bg-indigo-100 hd:text-indigo-800',
  2: 'hd:bg-blue-100 hd:text-blue-700',
  3: 'hd:bg-amber-100 hd:text-amber-800',
  4: 'hd:bg-emerald-100 hd:text-emerald-800',
  5: 'hd:bg-slate-200 hd:text-slate-700',
}

async function carregarChamado(id, visao, sinal) {
  carregando.value = true
  erro.value = ''
  naoEncontrado.value = false

  if (String(chamado.value?.id) !== String(id)) chamado.value = null

  try {
    const parametros = new URLSearchParams({
      meus: String(visao === 'meus'),
    })

    const endereco =
      '/api/chamados/' +
      encodeURIComponent(id) +
      '?' +
      parametros.toString()

    const resposta = await requisitarApi(endereco, {
      signal: sinal,
      cache: 'no-store',
    })

    if (sinal.aborted) return

    if (resposta.status === 404) {
      naoEncontrado.value = true
      return
    }

    if (resposta.status === 403) {
      erro.value = 'Sua conta não tem acesso a este chamado.'
      return
    }

    if (!resposta.ok) {
      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (!sinal.aborted) {
      chamado.value = dados
    }
  } catch (falha) {
    if (sinal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar o chamado.'
    console.error('Erro ao consultar chamado:', falha)
  } finally {
    if (!sinal.aborted) {
      carregando.value = false
    }
  }
}

watch([() => rota.params.id, visaoAtual], () => {
  erroAtribuicao.value = ''
})

watch(
  [() => rota.params.id, visaoAtual, tentativa],
  ([id, visao], anterior, aoLimpar) => {
    const controle = new AbortController()

    aoLimpar(() => controle.abort())
    carregarChamado(id, visao, controle.signal)
  },
  { immediate: true },
)
</script>

<template>
  <main
    class="hd:w-full hd:px-5 hd:py-7 hd:font-sans hd:sm:px-7 hd:lg:px-8"
  >
    <RouterLink
      :to="destinoLista"
      class="voltar-chamado"
    >
      <ArrowLeft :size="17" aria-hidden="true" />
      {{ origemConta ? 'Voltar para a conta' : 'Voltar para chamados' }}
    </RouterLink>

    <div
      v-if="carregando"
      role="status"
      class="hd:flex hd:items-center hd:gap-3 hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-6 hd:text-slate-600"
    >
      <LoaderCircle
        :size="22"
        class="hd:animate-spin hd:text-marca"
        aria-hidden="true"
      />
      Carregando chamado...
    </div>

    <section
      v-else-if="erro"
      class="hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-6"
    >
      <p
        role="alert"
        class="hd:m-0 hd:flex hd:items-center hd:gap-2 hd:text-red-700"
      >
        <AlertCircle :size="21" aria-hidden="true" />
        {{ erro }}
      </p>

      <button
        type="button"
        class="hd:mt-4 hd:inline-flex hd:cursor-pointer hd:items-center hd:gap-2 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-slate-700 hd:hover:bg-slate-50"
        @click="tentativa++"
      >
        <RefreshCw :size="17" aria-hidden="true" />
        Tentar novamente
      </button>
    </section>

    <section
      v-else-if="naoEncontrado"
      class="hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-6"
    >
      <h1 class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo">
        Chamado não encontrado
      </h1>

      <p class="hd:mb-0 hd:mt-2 hd:text-sm hd:text-slate-600">
        Volte para a lista para consultar os chamados disponíveis para sua conta.
      </p>
    </section>

    <article v-else-if="chamado">
      <header class="resumo-chamado">
        <div class="resumo-chamado-identidade">
          <p class="resumo-chamado-protocolo">
            <Ticket :size="15" aria-hidden="true" />
            {{ rotuloNumero }} #{{ chamado.numeroExibicao }}
          </p>

          <h1>{{ chamado.titulo || 'Sem título' }}</h1>

          <p class="resumo-chamado-data">
            <CalendarDays :size="15" aria-hidden="true" />
            Aberto em {{ formatarData(chamado.dataAbertura) }}
          </p>
        </div>

        <div class="resumo-chamado-acoes">
          <span
            class="hd:inline-flex hd:items-center hd:gap-1.5 hd:rounded-full hd:px-3 hd:py-1.5 hd:text-sm hd:font-semibold"
            :class="prioridade.classe"
          >
            <Flag :size="15" aria-hidden="true" />
            {{ prioridade.texto }}
          </span>

          <fieldset :disabled="alterandoChamado" aria-label="Ações do chamado">
            <AtribuirChamado
              :chamado="chamado"
              @atualizado="tentativa++"
              @erro="erroAtribuicao = $event"
              @ocupado="alterandoChamado = $event"
            />
          </fieldset>
        </div>
      </header>

      <p
        v-if="erroAtribuicao"
        role="alert"
        class="hd:mb-5 hd:rounded-lg hd:bg-red-50 hd:p-3 hd:text-sm hd:text-red-700"
      >
        {{ erroAtribuicao }}
      </p>

      <div
        class="hd:grid hd:grid-cols-1 hd:items-start hd:gap-5 hd:lg:grid-cols-[minmax(0,1.7fr)_minmax(280px,1fr)]"
      >
        <div
          class="conteudo-chamado hd:min-w-0 hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-6 hd:shadow-sm"
        >
          <section aria-labelledby="titulo-descricao">
            <h2
              id="titulo-descricao"
              class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo"
            >
              Descrição
            </h2>

            <p class="descricao hd:mb-0 hd:mt-4 hd:text-sm hd:leading-7 hd:text-slate-700">
              {{ chamado.descricao || 'Nenhuma descrição informada.' }}
            </p>
            <div v-if="chamado.anexos?.length" class="hd:mt-4">
              <h3 class="hd:mb-2 hd:text-sm hd:font-semibold">Anexos da descrição</h3>
              <AnexosMensagem
                :chamado-id="chamado.id"
                :visao="visaoAtual"
                :anexos="chamado.anexos"
                na-descricao
              />
            </div>
          </section>

          <atividadeChamado
            :chamado-id="chamado.id"
            :visao="visaoAtual"
          />
        </div>

        <aside
           aria-labelledby="titulo-informacoes"
           class="informacoes-chamado hd:min-w-0 hd:rounded-xl hd:border hd:border-solid
                  hd:border-slate-200 hd:bg-white hd:p-6 hd:shadow-sm"
        >
          <h2
            id="titulo-informacoes"
            class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo"
          >
            Informações do chamado
          </h2>

          <fieldset class="hd:m-0 hd:mt-4 hd:min-w-0 hd:rounded-xl hd:border hd:border-solid hd:border-blue-200 hd:bg-white hd:px-3 hd:pb-3 hd:pt-2" :disabled="alterandoChamado">
            <legend class="hd:px-1 hd:text-sm hd:font-semibold hd:text-blue-800">Situação do chamado</legend>
            <AlterarSituacaoChamado
              :chamado="chamado"
              :cores-situacao="coresSituacao"
              @atualizado="tentativa++"
              @erro="erroAtribuicao = $event"
              @ocupado="alterandoChamado = $event"
            />
          </fieldset>

          <dl class="hd:m-0 hd:mt-2">
            <div
              class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-100 hd:py-4"
            >
              <dt
                class="hd:flex hd:items-center hd:gap-2 hd:text-xs hd:font-semibold hd:text-slate-500"
              >
                <UserRound :size="17" aria-hidden="true" />
                Responsável
              </dt>

              <dd class="valor-pessoa">
                <span
                  v-if="chamado.responsavelNome"
                  :style="corAvatar(chamado.responsavelNome)"
                  class="avatar-informacoes"
                  aria-hidden="true"
                >
                  {{ obterIniciais(chamado.responsavelNome) }}
                </span>

                <span class="nome-pessoa">
                  {{
                    chamado.responsavelNome ||
                    (chamado.possuiResponsavel ? 'Nome não informado' : 'Não atribuído')
                  }}

                  <span
                    v-if="chamado.souResponsavel"
                    class="hd:ml-1 hd:text-xs hd:text-marca"
                  >
                    (você)
                  </span>
                </span>
              </dd>
            </div>

            <div
              class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-100 hd:py-4"
            >
              <dt
                class="hd:flex hd:items-center hd:gap-2 hd:text-xs hd:font-semibold hd:text-slate-500"
              >
                <UserRound :size="17" aria-hidden="true" />
                Solicitante
              </dt>

              <dd class="valor-pessoa">
                <span
                  v-if="chamado.solicitanteNome"
                  :style="corAvatar(chamado.solicitanteNome)"
                  class="avatar-informacoes"
                  aria-hidden="true"
                >
                  {{ obterIniciais(chamado.solicitanteNome) }}
                </span>

                <span class="nome-pessoa">
                  {{ chamado.solicitanteNome || 'Não identificado' }}
                </span>
              </dd>
            </div>

            <div
              class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-100 hd:py-4"
            >
              <dt
                class="hd:flex hd:items-center hd:gap-2 hd:text-xs hd:font-semibold hd:text-slate-500"
              >
                <Building2 :size="17" aria-hidden="true" />
                Setor
              </dt>

              <dd
                class="descricao hd:m-0 hd:mt-2 hd:text-sm hd:font-medium hd:text-titulo"
              >
                {{ chamado.setorNome || 'Não informado' }}
              </dd>
            </div>

            <div
              v-if="chamado.dataResolucao"
              class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-100 hd:py-4"
            >
              <dt
                class="hd:flex hd:items-center hd:gap-2 hd:text-xs hd:font-semibold hd:text-slate-500"
              >
                <CalendarDays :size="17" aria-hidden="true" />
                Data de resolução
              </dt>

              <dd class="hd:m-0 hd:mt-2 hd:text-sm hd:font-medium hd:text-titulo">
                {{ formatarData(chamado.dataResolucao) }}
              </dd>
            </div>

            <div
              class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-100 hd:py-4"
            >
              <dt
                class="hd:flex hd:items-center hd:gap-2 hd:text-xs hd:font-semibold hd:text-slate-500"
              >
                <CalendarDays :size="17" aria-hidden="true" />
                Data de abertura
              </dt>

              <dd class="hd:m-0 hd:mt-2 hd:text-sm hd:font-medium hd:text-titulo">
                {{ formatarData(chamado.dataAbertura) }}
              </dd>
            </div>

            <div class="hd:pt-4">
              <dt
                class="hd:flex hd:items-center hd:gap-2 hd:text-xs hd:font-semibold hd:text-slate-500"
              >
                <Ticket :size="17" aria-hidden="true" />
                {{ rotuloNumero }}
              </dt>

              <dd class="hd:m-0 hd:mt-2 hd:text-sm hd:font-semibold hd:text-marca">
                #{{ chamado.numeroExibicao }}
              </dd>
            </div>
          </dl>
          <ClassificacaoChamado
            :chamado="chamado"
            :visao="visaoAtual"
            :bloqueado="alterandoChamado"
            @atualizado="tentativa++"
            @ocupado="alterandoChamado = $event"
          />
        </aside>
      </div>
    </article>
   <AvisoPrioridadeChamado v-if="avisoDeSaida" @decidir="concluirAviso" />
  </main>
</template>

<style scoped>
.voltar-chamado {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  margin-bottom: 13px;
  padding: 5px 0;
  color: var(--cor-primaria, #065dff);
  font-size: 14px;
  font-weight: 600;
  text-decoration: none;
}

.voltar-chamado:hover {
  text-decoration: underline;
}

.resumo-chamado {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
  gap: 14px 20px;
  margin-bottom: 20px;
  padding: 17px 20px;
  border: 1px solid #d6e2ef;
  border-inline-start: 4px solid var(--cor-primaria, #065dff);
  border-radius: 10px;
  background: white;
}

.resumo-chamado h1 {
  margin: 6px 0 9px;
  color: #0f172a;
  font-size: clamp(23px, 2.5vw, 30px);
  letter-spacing: -0.025em;
  line-height: 1.2;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
}

.resumo-chamado-protocolo,
.resumo-chamado-data {
  display: flex;
  align-items: center;
  gap: 6px;
  margin: 0;
  color: #526579;
  font-size: 13px;
  line-height: 1.35;
}

.resumo-chamado-protocolo {
  color: #174e8e;
  font-weight: 700;
}

.resumo-chamado-acoes {
  display: flex;
  flex-direction: column;
  align-items: flex-end;
  gap: 9px;
}

.resumo-chamado-acoes fieldset {
  min-width: 0;
  margin: 0;
  padding: 0;
  border: 0;
}

@media (max-width: 560px) {
  .resumo-chamado {
    grid-template-columns: minmax(0, 1fr);
    padding: 14px 16px;
  }

  .resumo-chamado-acoes {
    flex-direction: row;
    flex-wrap: wrap;
    align-items: center;
  }
}

.descricao {
  white-space: pre-wrap;
  overflow-wrap: anywhere;
}

.conteudo-chamado,
.informacoes-chamado {
  border-color: #bfdbfe;
  background: linear-gradient(180deg, #eff6ff 0, white 110px);
}

.conteudo-chamado h2,
.informacoes-chamado h2 {
  color: #1e3a8a;
}

.informacoes-chamado dl > div {
  display: grid;
  grid-template-columns: minmax(112px, 0.85fr) minmax(0, 1.15fr);
  align-items: center;
  gap: 12px;
  padding: 14px 0;
  border-color: #1d4ed8;
}

.informacoes-chamado dt {
  font-size: 13px;
  color: #1e40af;
}

.informacoes-chamado dd {
  min-width: 0;
  margin: 0;
}

.valor-pessoa {
  display: flex;
  align-items: center;
  gap: 8px;
  font-size: 14px;
  color: #0f172a;
}

.avatar-informacoes {
  display: flex;
  flex: 0 0 32px;
  width: 32px;
  height: 32px;
  align-items: center;
  justify-content: center;
  border-radius: 50%;
  font-size: 11px;
  font-weight: 700;
}

.nome-pessoa {
  min-width: 0;
  overflow-wrap: anywhere;
}

@media (max-width: 480px) {
  .informacoes-chamado dl > div {
    grid-template-columns: 1fr;
    gap: 8px;
  }
}
</style>
