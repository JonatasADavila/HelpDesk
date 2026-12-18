<script setup>
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import PeriodoRelatorio from '../relatorios/PeriodoRelatorio.vue'

const GraficoChamados = defineAsyncComponent(() => import('../relatorios/GraficoChamados.vue'))
const props = defineProps({ id: { type: String, required: true } })
const router = useRouter()
const inicio = ref('')
const fim = ref('')
const intervalo = ref('dia')
const pessoaId = ref('')
const tentativa = ref(0)
const dados = ref(null)
const erro = ref('')
const carregando = ref(false)

const prioridades = [
  { id: null, nome: 'A classificar', cor: 'hd:border-slate-200 hd:bg-slate-50' },
  { id: 1, nome: 'Baixa', cor: 'hd:border-emerald-200 hd:bg-emerald-50' },
  { id: 2, nome: 'Média', cor: 'hd:border-amber-200 hd:bg-amber-50' },
  { id: 3, nome: 'Alta', cor: 'hd:border-orange-200 hd:bg-orange-50' },
  { id: 4, nome: 'Crítica', cor: 'hd:border-rose-200 hd:bg-rose-50' },
]
const pessoa = computed(() => dados.value?.pessoas?.find(item => item.id === pessoaId.value))
const pontosFiltrados = computed(() => {
  const porDia = dados.value?.porDia ?? []
  return pessoa.value ? porDia.filter(ponto => ponto.contaId === pessoa.value.id) : porDia
})

const cartoes = computed(() => {
  const totais = new Map(prioridades.map(({ id }) => [id, 0]))
  let total = 0

  for (const { prioridade, abertos } of pontosFiltrados.value) {
    const chave = totais.has(prioridade) ? prioridade : null
    totais.set(chave, totais.get(chave) + abertos)
    total += abertos
  }

  return [
    { nome: 'Chamados no período', valor: total, cor: 'hd:border-blue-200 hd:bg-blue-50' },
    ...prioridades.map(({ id, nome, cor }) => ({ nome, cor, valor: totais.get(id) })),
  ]
})

const pontos = computed(() => {
  if (!dados.value?.setor) return []
  if (pessoa.value) return pontosFiltrados.value

  const ids = dados.value.pessoas.map(pessoa => pessoa.id).sort()
  const grupos = new Map(dados.value.pessoas.map(pessoa => [pessoa.id, {
    contaId: pessoa.id,
    contaNome: pessoa.nomeCompleto,
    indiceCor: ids.indexOf(pessoa.id),
  }]))

  return [
    ...[...grupos.values()].map(grupo => ({ ...grupo, dia: dados.value.inicio, abertos: 0 })),
    ...pontosFiltrados.value.filter(ponto => grupos.has(ponto.contaId))
      .map(ponto => ({ ...ponto, ...grupos.get(ponto.contaId) })),
  ]
})

watch(tentativa, async (_valor, _anterior, limpar) => {
  const controle = new AbortController()
  limpar(() => controle.abort())
  carregando.value = true
  erro.value = ''

  const parametros = new URLSearchParams()
  if (inicio.value) parametros.set('inicio', inicio.value)
  if (fim.value) parametros.set('fim', fim.value)

  try {
    const url = '/api/contas/' + encodeURIComponent(props.id) + '/estatisticas?' + parametros
    const resposta = await requisitarApi(url, { signal: controle.signal })
    if (!resposta.ok) throw new Error()
    const resultado = await resposta.json()
    if (controle.signal.aborted) return

    dados.value = resultado
    if (pessoaId.value && !pessoa.value) pessoaId.value = ''
    inicio.value = resultado.inicio
    fim.value = resultado.fim
  } catch (falha) {
    if (controle.signal.aborted) return
    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }
    erro.value = 'Não foi possível carregar as estatísticas.'
  } finally {
    if (!controle.signal.aborted) carregando.value = false
  }
}, { immediate: true })
</script>

<template>
  <section class="hd:mt-4 hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-5">
    <header class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:pb-3">
      <h2 class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo">
        Estatísticas do setor<span v-if="dados?.setor"> · {{ dados.setor }}</span>
      </h2>
    </header>

    <div v-if="dados?.setor" class="hd:my-4 hd:flex hd:flex-wrap hd:items-end hd:justify-between hd:gap-4">
      <div class="hd:flex hd:flex-wrap hd:items-end hd:gap-3">
        <PeriodoRelatorio v-model:inicio="inicio" v-model:fim="fim" @aplicado="tentativa++" />

        <label class="hd:grid hd:gap-1 hd:text-sm hd:font-semibold">
          Pessoa
          <select v-model="pessoaId" aria-label="Pessoa"
            class="hd:min-h-10 hd:max-w-full hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:text-sm hd:font-normal">
            <option value="">Todas as pessoas do setor</option>
            <option v-for="item in dados.pessoas" :key="item.id" :value="item.id">
              {{ item.nomeCompleto }}
            </option>
          </select>
        </label>
      </div>

      <div class="intervalos" role="group" aria-label="Intervalo do gráfico">
        <button type="button" :aria-pressed="intervalo === 'dia'" @click="intervalo = 'dia'">Dias</button>
        <button type="button" :aria-pressed="intervalo === 'mes'" @click="intervalo = 'mes'">Meses</button>
      </div>
    </div>

    <p v-if="carregando" role="status">Carregando estatísticas...</p>
    <p v-else-if="erro" role="alert" class="hd:text-red-700">
      {{ erro }}
      <button type="button" class="hd:text-marca" @click="tentativa++">Tentar novamente</button>
    </p>
    <p v-else-if="!dados?.setor">Esta conta ainda está sem setor.</p>

    <template v-else>
      <p class="hd:m-0 hd:text-sm hd:font-semibold hd:text-slate-600">
        {{ pessoa ? pessoa.nomeCompleto + ' · Chamados por prioridade' : 'Chamados por pessoa' }}
      </p>

      <GraficoChamados
        v-model:intervalo="intervalo"
        :inicio="dados.inicio"
        :fim="dados.fim"
        :por-dia="pontos"
        :agrupar-por="pessoa ? 'prioridade' : 'conta'"
      />

      <dl class="hd:m-0 hd:mt-4 hd:grid hd:grid-cols-2 hd:gap-3 hd:border-0 hd:border-t hd:border-solid hd:border-slate-200 hd:pt-4 hd:md:grid-cols-3 hd:xl:grid-cols-6">
        <div
          v-for="cartao in cartoes"
          :key="cartao.nome"
          class="hd:flex hd:flex-col hd:gap-1 hd:rounded-xl hd:border hd:border-solid hd:px-3 hd:py-2.5"
          :class="cartao.cor"
        >
          <dt class="hd:order-2 hd:text-sm hd:text-slate-600">{{ cartao.nome }}</dt>
          <dd class="hd:m-0 hd:text-2xl hd:font-bold hd:text-titulo">{{ cartao.valor }}</dd>
        </div>
      </dl>
    </template>
  </section>
</template>

<style scoped>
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
