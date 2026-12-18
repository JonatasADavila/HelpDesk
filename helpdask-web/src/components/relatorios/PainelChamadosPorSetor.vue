<script setup>
import { computed, nextTick, ref, watch } from 'vue'
import CarregamentoArea from '../ui/CarregamentoArea.vue'
import { Color } from '@amcharts/amcharts5'
import DetalhesChamadosSetor from './DetalhesChamadosSetor.vue'
import GraficoRoscaSetor from './GraficoRoscaSetor.vue'

const props = defineProps({
  setores: { type: Array, required: true },
  filtrosAplicados: { type: String, required: true },
})

const setorSelecionadoId = ref(undefined)
const areaDetalhes = ref(null)
const carregandoSetor = ref(false)
const formatoNumero = new Intl.NumberFormat('pt-BR')
const formatoPercentual = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 1,
})

const matizesPorSetor = {
  comercial: 347,
  diretoria: 45,
  'financeiro/rh': 150,
  teleagendamento: 213,
}

const tons = [
  [0, 58, 52],
  [-8, 56, 69],
  [8, 44, 43],
  [14, 51, 60],
  [-15, 43, 48],
  [5, 48, 74],
  [-17, 50, 57],
  [16, 45, 50],
]

function corDoFuncionario(setor, indice) {
  const nome = setor.nome.toLocaleLowerCase('pt-BR').replace(/\s+/g, '')
  const matiz = setor.id == null ? 215 : (matizesPorSetor[nome] ?? (setor.id * 137.508) % 360)
  const [variacao, saturacao, luminosidade] = tons[indice % tons.length]
  const ajuste = 4 * indice / (indice + tons.length)

  const matizNormalizado = ((matiz + variacao + ajuste + 360) % 360) / 360
  const saturacaoNormalizada = (setor.id == null ? 16 : saturacao) / 100
  return Color.fromHSL(matizNormalizado, saturacaoNormalizada, luminosidade / 100).toCSSHex()
}

const cartoes = computed(() => props.setores.map(setor => {
  const funcionarios = [...setor.funcionarios]
    .sort((primeiro, segundo) => primeiro.id.localeCompare(segundo.id))
    .map((pessoa, indice) => ({ ...pessoa, cor: corDoFuncionario(setor, indice) }))
    .sort((primeiro, segundo) =>
      segundo.total - primeiro.total || primeiro.nome.localeCompare(segundo.nome, 'pt-BR'))
  const total = funcionarios.reduce((soma, pessoa) => soma + pessoa.total, 0)

  return {
    ...setor,
    funcionarios,
    total,
    fatias: funcionarios.filter(pessoa => pessoa.total > 0),
  }
}))

const setorSelecionado = computed(() =>
  cartoes.value.find(setor => setor.id === setorSelecionadoId.value))

watch(setorSelecionado, setor => {
  if (!setor) {
    setorSelecionadoId.value = undefined
    carregandoSetor.value = false
  }
})

function abrirDetalhes(setor) {
  if (setorSelecionadoId.value === setor.id) {
    if (!carregandoSetor.value) rolarParaDetalhes()
    return
  }

  carregandoSetor.value = true
  setorSelecionadoId.value = setor.id
}

function concluirAbertura() {
  carregandoSetor.value = false
}

function rolarParaDetalhes() {
  const area = areaDetalhes.value
  const setorId = setorSelecionadoId.value
  if (!area || carregandoSetor.value) return

  requestAnimationFrame(() => {
    if (areaDetalhes.value !== area || setorSelecionadoId.value !== setorId) return

    const cabecalho = document.querySelector('.area-cabecalho')
    const margem = (cabecalho?.getBoundingClientRect().height ?? 0) + 12
    const movimentoReduzido = window.matchMedia('(prefers-reduced-motion: reduce)').matches

    area.style.scrollMarginTop = margem + 'px'
    area.focus({ preventScroll: true })
    area.scrollIntoView({
      block: 'start',
      inline: 'nearest',
      behavior: movimentoReduzido ? 'instant' : 'smooth',
    })
  })
}

async function fecharDetalhes() {
  const origem = document.getElementById('rosca-setor-' + (setorSelecionadoId.value ?? 'sem-setor'))
  carregandoSetor.value = false
  setorSelecionadoId.value = undefined
  await nextTick()
  origem?.focus()
}
</script>
<template>
  <section
    aria-labelledby="titulo-chamados-por-setor"
    class="relatorio-painel painel-setores"
  >
    <header class="relatorio-painel-cabecalho">
      <div>
        <h2 id="titulo-chamados-por-setor">Chamados abertos por setor</h2>
        <p>Selecione um gráfico para ver as estatísticas do setor.</p>
      </div>
    </header>

    <p v-if="!cartoes.length" class="relatorio-mensagem">
      Nenhum setor encontrado para o filtro aplicado.
    </p>

    <div v-else class="grade-setores">
      <article
        v-for="setor in cartoes"
        :key="setor.id ?? 'sem-setor'"
        class="cartao-setor"
        :class="{ 'setor-selecionado': setorSelecionadoId === setor.id }"
      >
        <h3>{{ setor.nome }}</h3>

        <div
          :id="'rosca-setor-' + (setor.id ?? 'sem-setor')"
          class="rosca-setor"
          role="button"
          tabindex="0"
          :aria-label="'Ver evolução de chamados em ' + setor.nome"
          :aria-expanded="setorSelecionadoId === setor.id"
          :aria-busy="carregandoSetor && setorSelecionadoId === setor.id"
          :aria-controls="setorSelecionadoId === setor.id ? 'detalhes-chamados-setor' : undefined"
          @click.capture="abrirDetalhes(setor)"
          @keydown.enter.prevent="abrirDetalhes(setor)"
          @keydown.space.prevent="abrirDetalhes(setor)"
        >
          <GraficoRoscaSetor v-if="setor.total" :fatias="setor.fatias" />
          <div v-else class="rosca-vazia" aria-hidden="true"></div>

          <div class="total-setor">
            <strong>{{ formatoNumero.format(setor.total) }}</strong>
            <span>{{ setor.total === 1 ? 'chamado aberto' : 'chamados abertos' }}</span>
          </div>
        </div>

        <p v-if="!setor.funcionarios.length" class="setor-vazio">
          Nenhum funcionário vinculado.
        </p>

        <ul v-else class="legenda-setor" :aria-label="'Aberturas em ' + setor.nome">
          <li v-for="pessoa in setor.funcionarios" :key="pessoa.id">
            <span class="amostra-cor" :style="{ backgroundColor: pessoa.cor }" aria-hidden="true"></span>
            <span class="nome-funcionario">{{ pessoa.nome }}</span>
            <strong>{{ formatoNumero.format(pessoa.total) }}</strong>
            <span class="participacao">
              {{ formatoPercentual.format(setor.total ? pessoa.total / setor.total : 0) }}
            </span>
          </li>
        </ul>
      </article>
    </div>
  </section>

  <CarregamentoArea
    v-if="setorSelecionado"
    :ativo="carregandoSetor"
    mensagem="Carregando gráfico..."
    @fechado="rolarParaDetalhes"
  >
    <div id="detalhes-chamados-setor" ref="areaDetalhes" tabindex="-1">
      <DetalhesChamadosSetor
        :key="setorSelecionado.id ?? 'sem-setor'"
        :setor="setorSelecionado"
        :filtros-aplicados="filtrosAplicados"
        @fechar="fecharDetalhes"
        @pronto="concluirAbertura"
      />
    </div>
  </CarregamentoArea>
</template>


<style scoped>
.grade-setores {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 226px), 1fr));
  gap: 1px;
  border-radius: 0 0 9px 9px;
  overflow: hidden;
  background: var(--relatorio-linha);
}

.cartao-setor {
  min-width: 0;
  padding: 16px 15px 12px;
  background: var(--cor-superficie);
}

.cartao-setor h3 {
  margin: 0;
  overflow-wrap: anywhere;
  font-size: 15px;
}

.setor-selecionado {
  box-shadow: inset 0 3px var(--relatorio-azul);
  background: #f7faff;
}

.setor-vazio {
  margin: 0;
  color: var(--relatorio-secundario);
  font-size: 13px;
}

.rosca-setor {
  position: relative;
  display: grid;
  place-items: center;
  height: 184px;
  margin: 4px 0 8px;
  border-radius: 8px;
  cursor: pointer;
}

.rosca-setor:focus-visible {
  outline: 2px solid #2563eb;
  outline-offset: 2px;
}

.rosca-vazia {
  box-sizing: border-box;
  width: 164px;
  max-width: 90%;
  aspect-ratio: 1;
  border: 34px solid #eef2f7;
  border-radius: 50%;
}

.total-setor {
  position: absolute;
  inset: 0;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  color: #475569;
  font-size: 11px;
  pointer-events: none;
}

.total-setor strong {
  color: #0f172a;
  font-size: 27px;
  line-height: 1.15;
}

.legenda-setor {
  margin: 0;
  padding: 0;
  border-top: 1px solid #e2e8f0;
  list-style: none;
  color: #0f172a;
  font-size: 13px;
  font-variant-numeric: tabular-nums;
}

.legenda-setor li {
  display: grid;
  grid-template-columns: 10px minmax(0, 1fr) auto minmax(42px, auto);
  align-items: center;
  gap: 8px;
  padding: 8px 0;
}

.legenda-setor li + li {
  border-top: 1px solid #f1f5f9;
}

.amostra-cor {
  width: 10px;
  height: 10px;
  border-radius: 3px;
}

.nome-funcionario {
  overflow-wrap: anywhere;
}

.participacao {
  color: #475569;
  text-align: right;
}

.rosca-setor :deep(.setor-atalho),
.rosca-setor :deep(.lucide-arrow-down-right) {
  display: none !important;
}

.painel-setores > header {
  padding: 16px 20px;
  border: 0;
  border-radius: 9px 9px 0 0;
  background: var(--cor-menu, #203342);
  color: #fff;
}

.painel-setores > header h2 {
  margin: 0;
  color: #fff;
  font-size: 19px;
  line-height: 1.25;
}

.painel-setores > header p {
  margin: 5px 0 0;
  color: #dbe5ef;
  font-size: 13px;
}

#detalhes-chamados-setor {
  margin-block-start: 20px;
}

.painel-setores {
  margin-block-start: 20px;
}
</style>
