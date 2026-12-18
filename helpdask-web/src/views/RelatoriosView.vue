<script setup>
import { computed, onBeforeUnmount, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import GraficoChamados from '../components/relatorios/GraficoChamados.vue'
import PainelChamadosPorSetor from '../components/relatorios/PainelChamadosPorSetor.vue'
import { requisitarApi, SessaoExpiradaError } from '../services/api'
import PeriodoRelatorio from '../components/relatorios/PeriodoRelatorio.vue'
import CarregamentoArea from '../components/ui/CarregamentoArea.vue'

const router = useRouter()
const filtros = reactive({
  inicio: '',
  fim: '',
  setorId: '',
  categoriaId: '',
  prioridade: '',
})
const setores = ref([])
const categorias = ref([])
const relatorio = ref(null)
const filtrosAplicados = ref('')
const carregando = ref(true)
const erro = ref('')
const erroFiltros = ref('')
const agruparPor = ref('prioridade')
const intervalo = ref('dia')
const indicador = ref('abertos')
const tipoTempo = ref('corridos')
const controleFiltros = new AbortController()
let controleConsulta = null

const nomesPrioridade = { 1: 'Baixa', 2: 'Média', 3: 'Alta', 4: 'Crítica' }
const camposMedia = {
  corridos: 'mediaMinutosCorridos',
  uteis: 'mediaMinutosUteis',
  semEspera: 'mediaMinutosSemEspera',
}

function formatarTempo(valor) {
  if (typeof valor !== 'number') return '—'

  const minutos = Math.round(valor)
  const horas = Math.floor(minutos / 60)
  return horas ? `${horas} h ${minutos % 60} min` : `${minutos} min`
}

const cartoes = computed(() => {
  const resumo = relatorio.value?.resumo
  if (!resumo) return []

  return [
    { nome: 'Aberturas no período', valor: resumo.abertos },
    { nome: 'Fechamentos no período', valor: resumo.fechados },
    { nome: 'Abertos no período e ainda sem fechar', valor: resumo.aindaNaoFechados },
    { nome: 'Tempo médio até fechar', valor: formatarTempo(resumo[camposMedia[tipoTempo.value]]) },
  ]
})

async function tratarAcesso(falha) {
  if (falha instanceof SessaoExpiradaError) {
    await router.replace({ name: 'login' })
    return true
  }

  return false
}

async function carregarFiltros() {
  const sinal = controleFiltros.signal

  try {
    const resposta = await requisitarApi('/api/relatorios/chamados/filtros', {
      cache: 'no-store',
      signal: sinal,
    })

    if (!resposta.ok) throw new Error('Falha ao carregar filtros.')

    const dados = await resposta.json()
    if (sinal.aborted) return

    setores.value = dados.setores
    categorias.value = dados.categorias
  } catch (falha) {
    if (sinal.aborted || await tratarAcesso(falha)) return

    erroFiltros.value = 'Não foi possível carregar as opções de setor e categoria.'
  }
}

async function carregarRelatorio() {
  controleConsulta?.abort()
  const atual = new AbortController()
  controleConsulta = atual
  carregando.value = true
  erro.value = ''

  try {
    const parametros = new URLSearchParams()

    for (const [chave, valor] of Object.entries(filtros)) {
      if (valor !== '') parametros.set(chave, String(valor))
    }

    const resposta = await requisitarApi(`/api/relatorios/chamados?${parametros}`, {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (atual.signal.aborted) return

    if (resposta.status === 403) {
      await router.replace({ name: 'chamados' })
      return
    }

    const dados = await resposta.json().catch(() => null)
    if (atual.signal.aborted) return

    if (!resposta.ok || !dados?.resumo || !Array.isArray(dados.porDia)) {
      erro.value = dados?.mensagem || 'Não foi possível carregar o relatório.'
      return
    }

    parametros.set('inicio', dados.inicio)
    parametros.set('fim', dados.fim)
    filtrosAplicados.value = parametros.toString()
    relatorio.value = dados
    filtros.inicio = dados.inicio
    filtros.fim = dados.fim
  } catch (falha) {
    if (atual.signal.aborted || await tratarAcesso(falha)) return

    erro.value = 'Não foi possível carregar o relatório.'
  } finally {
    if (controleConsulta === atual && !atual.signal.aborted) {
      carregando.value = false
    }
  }
}

onMounted(() => {
  void carregarFiltros()
  void carregarRelatorio()
})

onBeforeUnmount(() => {
  controleFiltros.abort()
  controleConsulta?.abort()
})
</script>

<template>
  <main class="pagina-relatorios hd:w-full hd:px-5 hd:py-7 hd:font-sans hd:sm:px-7">
    <h1 class="titulo-relatorio hd:m-0 hd:text-3xl hd:font-bold hd:text-titulo">Relatórios</h1>

    <form class="painel-filtros hd:mt-5" @submit.prevent="carregarRelatorio">
      <fieldset :disabled="carregando" class="filtros-relatorio">
        <PeriodoRelatorio
          v-model:inicio="filtros.inicio"
          v-model:fim="filtros.fim"
          @aplicado="carregarRelatorio"
        />

        <label>
          Setor
          <select v-model="filtros.setorId">
            <option value="">Todos os setores</option>
            <option value="0">Sem setor</option>
            <option v-for="setor in setores" :key="setor.id" :value="setor.id">
              {{ setor.nome }}
            </option>
          </select>
        </label>

        <label>
          Categoria
          <select v-model="filtros.categoriaId">
            <option value="">Todas as categorias</option>
            <option value="0">Sem categoria</option>
            <option v-for="categoria in categorias" :key="categoria.id" :value="categoria.id">
              {{ categoria.nome }}
            </option>
          </select>
        </label>

        <label>
          Prioridade
          <select v-model="filtros.prioridade">
            <option value="">Todas as prioridades</option>
            <option v-for="(nome, id) in nomesPrioridade" :key="id" :value="id">
              {{ nome }}
            </option>
          </select>
        </label>

        <button
          type="submit"
          class="aplicar-filtros hd:self-end hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold hd:text-white hd:disabled:opacity-50"
        >
          Aplicar filtros
        </button>
      </fieldset>
    </form>

    <p v-if="erroFiltros" role="status" class="hd:mt-3 hd:text-sm hd:text-slate-600">
      {{ erroFiltros }}
    </p>
    <CarregamentoArea :ativo="carregando">
      <p v-if="!carregando && erro" role="alert" class="hd:mt-5 hd:text-red-700">
        {{ erro }}
      </p>

    <template v-else-if="relatorio">
      <section class="hd:mt-5 hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-5">
        <header class="hd:mb-4 hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:pb-3">
          <h2 class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo">
            Tendências de atendimento
          </h2>
        </header>

        <div class="controles-grafico">
          <div class="filtros-relatorio">
          <label>
             Indicador
            <select v-model="indicador">
              <option value="abertos">Aberturas</option>
              <option value="fechados">Fechamentos</option>
              <option value="tempo">Tempo médio até fechar</option>
            </select>
          </label>

          <label>
            Agrupar por
            <select v-model="agruparPor">
              <option value="prioridade">Prioridade</option>
              <option value="setor">Setor</option>
            </select>
          </label>

          <label>
            Tipo de tempo
            <select v-model="tipoTempo">
              <option value="corridos">Horas corridas</option>
              <option value="uteis">Horas úteis</option>
              <option value="semEspera">Sem espera pelo funcionário</option>
            </select>
          </label>
          </div>
          <div class="intervalos" role="group" aria-label="Intervalo do gráfico">
            <button type="button" :aria-pressed="intervalo === 'dia'" @click="intervalo = 'dia'">
              Dias
            </button>
            <button type="button" :aria-pressed="intervalo === 'mes'" @click="intervalo = 'mes'">
              Meses
            </button>
          </div>
        </div>

        <GraficoChamados
          v-model:intervalo="intervalo"
          :inicio="relatorio.inicio"
          :fim="relatorio.fim"
          :por-dia="relatorio.porDia"
          :agrupar-por="agruparPor"
          :indicador="indicador"
          :tipo-tempo="tipoTempo"
        />

        <dl class="hd:m-0 hd:mt-5 hd:grid hd:gap-4 hd:border-0 hd:border-t hd:border-solid hd:border-slate-200 hd:pt-4 hd:sm:grid-cols-2 hd:xl:grid-cols-4">
          <div
            v-for="cartao in cartoes"
            :key="cartao.nome"
            class="indicador-relatorio hd:flex hd:flex-col hd:gap-1"
          >
            <dt class="hd:order-2 hd:text-sm hd:text-slate-600">{{ cartao.nome }}</dt>
            <dd class="hd:order-1 hd:m-0 hd:text-3xl hd:font-bold hd:text-titulo">
              {{ cartao.valor }}
            </dd>
          </div>
        </dl>

        <p class="hd:mb-0 hd:mt-3 hd:text-xs hd:text-slate-600">
          Fechamentos e médias usam os registros de fechamento do histórico.
        </p>
      </section>

      <PainelChamadosPorSetor
        v-if="Array.isArray(relatorio.aberturasPorFuncionario)"
        :setores="relatorio.aberturasPorFuncionario"
        :filtros-aplicados="filtrosAplicados"
      />
    </template>
   </CarregamentoArea>
  </main>
</template>

<style scoped>
.filtros-relatorio {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  min-width: 0;
  margin-inline: 0;
  padding: 0;
  border: 0;
}

.filtros-relatorio label {
  display: grid;
  gap: 5px;
  min-width: 140px;
  font-size: 13px;
  font-weight: 600;
}

.filtros-relatorio input,
.filtros-relatorio select {
  box-sizing: border-box;
  min-height: 40px;
  padding: 8px 10px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  color: #0f172a;
  font: inherit;
  font-weight: 400;
}
.painel-filtros {
  padding: 14px 16px;
  border: 1px solid #dbe4ed;
  border-radius: 12px;
  background: white;
}
.painel-filtros label { flex: 1 1 140px; }
.aplicar-filtros { min-height: 40px; white-space: nowrap; }
.controles-grafico {
  display: flex;
  flex-wrap: wrap;
  align-items: end;
  justify-content: space-between;
  gap: 14px;
  margin-bottom: 12px;
}
.indicador-relatorio {
  padding: 12px 14px;
  border: 1px solid #dbeafe;
  border-radius: 10px;
  background: #f8fbff;
}
@media (max-width: 520px) {
  .aplicar-filtros { width: 100%; }
}
.intervalos {
  display: inline-flex;
  gap: 4px;
  padding: 4px;
  border-radius: 999px;
  background: #f1f5f9;
}

.intervalos button {
  padding: 6px 16px;
  border: 0;
  border-radius: 999px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  cursor: pointer;
}

.intervalos button[aria-pressed='true'] {
  background: white;
  color: #1e3a8a;
  font-weight: 600;
  box-shadow: 0 1px 3px rgb(15 23 42 / 12%);
}
</style>

<style scoped>
.pagina-relatorios {
  width: min(100%, 1540px);
  margin-inline: auto;
  padding: 24px clamp(14px, 2.8vw, 38px) 36px;
}

.pagina-relatorios .titulo-relatorio {
  margin: 0 0 18px;
  padding: 17px 22px;
  border-radius: 8px;
  background: var(--cor-menu, #203342);
  color: #fff;
  font-size: clamp(25px, 3vw, 32px);
  font-weight: 700;
  letter-spacing: -0.03em;
}

.pagina-relatorios :is(.painel-filtros, .relatorio-filtros) {
  padding: 14px 16px;
  border: 1px solid #d2dde6;
  border-radius: 8px;
  background: #fff;
}

.pagina-relatorios :is(.aplicar-filtros, .relatorio-aplicar) {
  background: #174e8e;
  border-radius: 6px;
}

.pagina-relatorios section:has(> dl > .indicador-relatorio) {
  display: flex;
  flex-direction: column;
}

.pagina-relatorios dl:has(> .indicador-relatorio) {
  order: -1;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 0;
  margin: 0 0 20px;
  padding: 0;
  border: 1px solid #d9e2e9;
  border-radius: 6px;
}

.pagina-relatorios .indicador-relatorio {
  padding: 14px 16px;
  border: 0;
  border-radius: 0;
  background: transparent;
}

.pagina-relatorios .indicador-relatorio + .indicador-relatorio {
  border-inline-start: 1px solid #d9e2e9;
}

.pagina-relatorios .controles-grafico {
  padding: 10px 12px;
  border-radius: 6px;
  background: #f1f5f9;
}

.pagina-relatorios :deep(section:not(.painel-setores) .grade-setores) {
  gap: 1px;
  border: 1px solid #d9e2e9;
  border-radius: 8px;
  overflow: hidden;
  background: #d9e2e9;
}

.pagina-relatorios :deep(section:not(.painel-setores) .cartao-setor) {
  padding: 15px;
  border: 0;
  border-radius: 0;
}

.pagina-relatorios :deep(section:not(.painel-setores) .rosca-setor) {
  height: 184px;
}

.pagina-relatorios :deep(section:not(.painel-setores) .rosca-vazia) {
  width: 164px;
  border-width: 34px;
}

@media (max-width: 650px) {
  .pagina-relatorios dl:has(> .indicador-relatorio) {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .pagina-relatorios .indicador-relatorio:nth-child(3) {
    border-inline-start: 0;
  }

  .pagina-relatorios .indicador-relatorio:nth-child(n + 3) {
    border-top: 1px solid #d9e2e9;
  }
}
</style>
