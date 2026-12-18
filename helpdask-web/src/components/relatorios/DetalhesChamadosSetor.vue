<script setup>
import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import GraficoChamados from './GraficoChamados.vue'

const props = defineProps({
  setor: { type: Object, required: true },
  filtrosAplicados: { type: String, required: true },
})

const emit = defineEmits(['fechar', 'pronto'])

const router = useRouter()
const dados = ref(null)
const carregando = ref(false)
const graficoPronto = ref(false)
const erro = ref('')
const pessoaId = ref('')
const intervalo = ref('dia')
const tentativa = ref(0)

const prioridades = [
  { id: null, nome: 'A classificar', cor: '#94a3b8' },
  { id: 1, nome: 'Baixa', cor: '#34d399' },
  { id: 2, nome: 'Média', cor: '#fbbf24' },
  { id: 3, nome: 'Alta', cor: '#fb923c' },
  { id: 4, nome: 'Crítica', cor: '#fb7185' },
]

const pessoa = computed(() => props.setor.funcionarios.find(item => item.id === pessoaId.value))
const pontosDaPessoa = computed(() =>
  dados.value?.porDia.filter(ponto => ponto.contaId === pessoa.value?.id) ?? [])

const pontos = computed(() => {
  if (!dados.value) return []

  const dia = dados.value.inicio
  if (pessoa.value) {
    return [
      ...prioridades.map(({ id }) => ({ dia, prioridade: id, abertos: 0 })),
      ...pontosDaPessoa.value,
    ]
  }

  const grupos = new Map(props.setor.funcionarios.map(item => [item.id, {
    contaId: item.id,
    contaNome: item.nome,
    corConta: item.cor,
  }]))

  return [
    ...[...grupos.values()].map(grupo => ({ ...grupo, dia, abertos: 0 })),
    ...dados.value.porDia.filter(ponto => grupos.has(ponto.contaId))
      .map(ponto => ({ ...ponto, ...grupos.get(ponto.contaId) })),
  ]
})

const cartoes = computed(() => {
  const totais = new Map()
  let total = 0

  for (const { prioridade, abertos } of pontosDaPessoa.value) {
    totais.set(prioridade, (totais.get(prioridade) ?? 0) + abertos)
    total += abertos
  }

  return [
    { nome: 'Chamados no período', cor: '#174e8e', valor: total },
    ...prioridades.map(({ id, nome, cor }) => ({ nome, cor, valor: totais.get(id) ?? 0 })),
  ]
})

watch([() => props.filtrosAplicados, tentativa], async (_valores, _anteriores, limpar) => {
  const controle = new AbortController()
  const sinal = controle.signal
  limpar(() => controle.abort())
  erro.value = ''
  carregando.value = true
  graficoPronto.value = false
  dados.value = null

  const parametros = new URLSearchParams(props.filtrosAplicados)
  parametros.set('setorId', String(props.setor.id ?? 0))

  try {
    const resposta = await requisitarApi('/api/relatorios/chamados/funcionarios?' + parametros, {
      cache: 'no-store',
      signal: sinal,
    })
    const resultado = await resposta.json().catch(() => null)
    if (sinal.aborted) return

    if (resposta.status === 403) {
      await router.replace({ name: 'chamados' })
      return
    }

    if (!resposta.ok || !resultado?.inicio || !resultado?.fim || !Array.isArray(resultado.porDia)) {
      erro.value = resultado?.mensagem || 'Não foi possível carregar a evolução do setor.'
      return
    }

    await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))
    if (!sinal.aborted) dados.value = resultado
  } catch (falha) {
    if (sinal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar a evolução do setor.'
  } finally {
    if (!sinal.aborted) carregando.value = false
  }
}, { immediate: true })

const preparando = computed(() =>
  carregando.value || Boolean(dados.value && props.setor.funcionarios.length && !graficoPronto.value),
)

watch(preparando, ativo => {
  if (!ativo) emit('pronto')
}, { flush: 'post' })
</script>

<template>
  <section
    class="relatorio-painel detalhes-setor"
    aria-labelledby="titulo-evolucao-setor"
    :aria-busy="preparando"
  >
    <header class="relatorio-painel-cabecalho">
      <div>
        <h2 id="titulo-evolucao-setor">Chamados · {{ setor.nome }}</h2>
        <p v-if="dados && setor.funcionarios.length">
          {{ pessoa ? 'Chamados por prioridade' : 'Chamados por funcionário' }}
        </p>
      </div>

      <button type="button" class="fechar-grafico" @click="$emit('fechar')">
        Fechar gráfico
      </button>
    </header>

    <p v-if="carregando" role="status" class="relatorio-mensagem">
      Carregando evolução do setor...
    </p>
    <p v-else-if="erro" role="alert" class="relatorio-mensagem relatorio-erro">
      {{ erro }}
      <button type="button" class="relatorio-botao-secundario" @click="tentativa++">
        Tentar novamente
      </button>
    </p>
    <p v-else-if="!setor.funcionarios.length" class="relatorio-mensagem">
      Nenhum funcionário vinculado a este setor.
    </p>

    <template v-else-if="dados">
      <div class="relatorio-controles">
        <label>
          Funcionário
          <select v-model="pessoaId">
            <option value="">Todos os funcionários do setor</option>
            <option v-for="item in setor.funcionarios" :key="item.id" :value="item.id">
              {{ item.nome }}
            </option>
          </select>
        </label>

        <div class="relatorio-intervalos detalhes-setor-intervalos" role="group" aria-label="Intervalo do gráfico">
          <button type="button" :aria-pressed="intervalo === 'dia'" @click="intervalo = 'dia'">
            Dias
          </button>
          <button type="button" :aria-pressed="intervalo === 'mes'" @click="intervalo = 'mes'">
            Meses
          </button>
        </div>
      </div>

      <div class="relatorio-grafico">
        <GraficoChamados
          v-model:intervalo="intervalo"
          :inicio="dados.inicio"
          :fim="dados.fim"
          :por-dia="pontos"
          :agrupar-por="pessoa ? 'prioridade' : 'conta'"
          :mostrar-zeros="true"
          compacto
          @pronto="graficoPronto = true"
        />
      </div>

      <dl v-if="pessoa" class="relatorio-resumo-pessoa">
        <div v-for="cartao in cartoes" :key="cartao.nome">
          <dt>
            <span class="relatorio-amostra" :style="{ backgroundColor: cartao.cor }" aria-hidden="true"></span>
            {{ cartao.nome }}
          </dt>
          <dd>{{ cartao.valor }}</dd>
        </div>
      </dl>
    </template>
  </section>
</template>

<style scoped>
.detalhes-setor {
  overflow: hidden;
  border-radius: 10px;
  background: var(--cor-superficie, #fff);
}

.fechar-grafico {
  min-width: 123px;
  min-height: 40px;
  padding: 6px 13px;
  border: 1px solid transparent;
  border-radius: 6px;
  background: var(--relatorio-azul, #174e8e);
  color: #fff;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.fechar-grafico:hover {
  background: #143e71;
}

.fechar-grafico:focus-visible {
  outline: 2px solid var(--relatorio-azul, #174e8e);
  outline-offset: 3px;
}

.detalhes-setor-intervalos {
  margin-inline-start: auto;
}

.detalhes-setor .relatorio-painel-cabecalho {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 15px 20px;
  border-bottom: 1px solid #d9e2e9;
  background: #fff;
}

.detalhes-setor .relatorio-painel-cabecalho h2 {
  margin: 0;
  color: #182d40;
  font-size: 19px;
  line-height: 1.25;
}

.detalhes-setor .relatorio-painel-cabecalho p {
  margin: 5px 0 0;
  color: #506476;
  font-size: 13px;
}

.detalhes-setor .relatorio-controles {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 10px 16px;
  padding: 12px 20px;
  border-bottom: 1px solid #d9e2e9;
  background: #f6f8fb;
}

.detalhes-setor .relatorio-controles label {
  display: grid;
  gap: 5px;
  min-width: 0;
  color: #182d40;
  font-size: 13px;
  font-weight: 700;
}

.detalhes-setor .relatorio-controles select {
  max-width: 100%;
  min-height: 36px;
  padding: 0 10px;
  border: 1px solid #cdd9e3;
  border-radius: 6px;
  background: #fff;
  color: #182d40;
  font: 400 13px Arial, sans-serif;
}

.detalhes-setor .detalhes-setor-intervalos {
  display: inline-flex;
  margin-inline-start: auto;
  overflow: hidden;
  border: 1px solid #cdd9e3;
  border-radius: 6px;
}

.detalhes-setor .detalhes-setor-intervalos button {
  min-height: 34px;
  padding: 6px 12px;
  border: 0;
  background: #fff;
  color: #506476;
  font: 400 13px Arial, sans-serif;
  cursor: pointer;
}

.detalhes-setor .detalhes-setor-intervalos button + button {
  border-inline-start: 1px solid #cdd9e3;
}

.detalhes-setor .detalhes-setor-intervalos button[aria-pressed='true'] {
  background: #eaf0f7;
  color: #174e8e;
  font-weight: 700;
}

.detalhes-setor .detalhes-setor-intervalos button:focus-visible {
  outline: 2px solid #174e8e;
  outline-offset: -3px;
}

.detalhes-setor .relatorio-grafico {
  min-width: 0;
  padding: 4px 15px 0;
}

.detalhes-setor .relatorio-grafico :deep(.area-grafico) {
  height: clamp(285px, 30vw, 360px);
}
</style>
