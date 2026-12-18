<script setup>
import { computed, ref, watchEffect } from 'vue'
import * as am5 from '@amcharts/amcharts5'
import * as am5xy from '@amcharts/amcharts5/xy'
import portugues from '@amcharts/amcharts5/locales/pt_BR'

const props = defineProps({
  inicio: { type: String, required: true },
  fim: { type: String, required: true },
  porDia: { type: Array, required: true },
  agruparPor: { type: String, default: 'prioridade' },
  indicador: { type: String, default: 'abertos' },
  tipoTempo: { type: String, default: 'corridos' },
  mostrarZeros: { type: Boolean, default: false },
})

const emit = defineEmits(['pronto'])
const areaGrafico = ref(null)
const intervalo = defineModel('intervalo', { type: String, default: 'dia' })

const coresSetores = {
  teleagendamento: '#3b82f6',
  comercial: '#ef4444',
  'financeiro/rh': '#22c55e',
  diretoria: '#eab308',
}

const prioridades = {
  1: { nome: 'Baixa', cor: '#34d399' },
  2: { nome: 'Média', cor: '#fbbf24' },
  3: { nome: 'Alta', cor: '#fb923c' },
  4: { nome: 'Crítica', cor: '#fb7185' },
}

const camposTempo = {
  corridos: 'somaMinutosCorridos',
  uteis: 'somaMinutosUteis',
  semEspera: 'somaMinutosSemEspera',
}

const coresPessoas = ['#2563eb', '#ea580c', '#7c3aed', '#047857', '#be185d', '#0891b2', '#a16207']

function identificarGrupo(item) {
  if (props.agruparPor === 'conta') {
    return {
      id: item.contaId,
      nome: item.contaNome,
      cor: item.corConta ?? coresPessoas[item.indiceCor] ??
        am5.Color.fromHSL((item.indiceCor * 0.381966) % 1, 0.7, 0.45).toCSSHex(),
    }
  }

  if (props.agruparPor === 'setor') {
    const nome = item.setorNome || 'Sem setor'
    const chaveCor = nome.toLocaleLowerCase('pt-BR').replace(/\s/g, '')

    return {
      id: item.setorId ?? 'sem-setor',
      nome,
      cor: coresSetores[chaveCor] ?? '#94a3b8',
    }
  }

  return {
    id: item.prioridade ?? 'sem-prioridade',
    ...(prioridades[item.prioridade] ?? { nome: 'A classificar', cor: '#94a3b8' }),
  }
}

function chaveDoPeriodo(dia, mensal) {
  return mensal ? `${dia.slice(0, 7)}-01` : dia
}

const series = computed(() => {
  const mensal = intervalo.value === 'mes'
  const tempo = props.indicador === 'tempo'
  const grupos = new Map()
  const datas = []
  const cursor = new Date(`${chaveDoPeriodo(props.inicio, mensal)}T00:00:00Z`)
  const fim = new Date(`${chaveDoPeriodo(props.fim, mensal)}T00:00:00Z`)

  while (cursor <= fim) {
    datas.push(cursor.toISOString().slice(0, 10))

    if (mensal) {
      cursor.setUTCMonth(cursor.getUTCMonth() + 1)
    } else {
      cursor.setUTCDate(cursor.getUTCDate() + 1)
    }
  }

  for (const item of props.porDia) {
    const grupo = identificarGrupo(item)

    if (!grupos.has(grupo.id)) {
      grupos.set(grupo.id, { ...grupo, periodos: new Map() })
    }

    const periodo = chaveDoPeriodo(item.dia, mensal)
    const periodos = grupos.get(grupo.id).periodos
    const valores = periodos.get(periodo) ?? { soma: 0, quantidade: 0 }

    if (tempo) {
      valores.soma += item[camposTempo[props.tipoTempo]] ?? 0
      valores.quantidade += item.comDuracao
    } else {
      valores.soma += item[props.indicador] ?? 0
    }

    periodos.set(periodo, valores)
  }

  const gruposOrdenados = [...grupos.values()]

  if (props.agruparPor === 'prioridade') {
    const ordem = { 'sem-prioridade': 0, 1: 1, 2: 2, 3: 3, 4: 4 }
    gruposOrdenados.sort((a, b) => (ordem[a.id] ?? 5) - (ordem[b.id] ?? 5))
  }

  return gruposOrdenados.map((grupo) => ({
    nome: grupo.nome,
    cor: grupo.cor,
    pontos: datas.map((dia) => {
      const valores = grupo.periodos.get(dia)

      return {
        nomeGrupo: grupo.nome,
        data: Date.parse(`${dia}T00:00:00Z`),
        valor: tempo
          ? (valores?.quantidade ? valores.soma / valores.quantidade / 60 : null)
          : (valores?.soma ?? 0),
      }
    }),
  }))
})

const temDados = computed(() =>
  ((props.agruparPor === 'conta' || props.mostrarZeros) && series.value.length > 0) ||
  series.value.some((serie) =>
    serie.pontos.some((ponto) =>
      props.indicador === 'tempo' ? ponto.valor !== null : ponto.valor > 0,
    ),
  ),
)

watchEffect((aoLimpar) => {
  const elemento = areaGrafico.value
  if (!elemento || !temDados.value) return

  const raiz = am5.Root.new(elemento)
  aoLimpar(() => raiz.dispose())

  raiz.locale = portugues
  raiz.utc = true

  const mensal = intervalo.value === 'mes'
  const tempo = props.indicador === 'tempo'

  const grafico = raiz.container.children.push(am5xy.XYChart.new(raiz, {
    layout: raiz.verticalLayout,
    panX: false,
    panY: false,
  }))

  const eixoX = grafico.xAxes.push(am5xy.DateAxis.new(raiz, {
    baseInterval: { timeUnit: mensal ? 'month' : 'day', count: 1 },
    tooltip: am5.Tooltip.new(raiz, {}),
    tooltipDateFormat: mensal ? 'MMM/yyyy' : 'dd/MM/yyyy',
    dateFormats: { day: 'dd/MM', month: 'MMM/yy' },
    periodChangeDateFormats: { day: 'dd/MM', month: 'MMM/yy' },
    renderer: am5xy.AxisRendererX.new(raiz, { minGridDistance: 58 }),
  }))

  const eixoY = grafico.yAxes.push(am5xy.ValueAxis.new(raiz, {
    min: 0,
    maxDeviation: 0,
    maxPrecision: tempo ? undefined : 0,
    numberFormat: tempo ? "#.## 'h'" : '0',
    renderer: am5xy.AxisRendererY.new(raiz, { minGridDistance: 36 }),
  }))

  const valor = tempo ? '{valueY.formatNumber("#.##")} h' : '{valueY.formatNumber("0")}'
  const tooltipText = `[bold]{nomeGrupo}: ${valor}[/]`

  for (const dados of series.value) {
    const cor = am5.Color.fromString(dados.cor)
    const tooltip = am5.Tooltip.new(raiz, {
      pointerOrientation: 'down',
      marginBottom: 3,
      labelText: tooltipText,
    })
    tooltip.label.setAll({
      fontSize: 16,
      fontWeight: '700',
      paddingTop: 4,
      paddingBottom: 4,
      paddingLeft: 8,
      paddingRight: 8,
    })
    const serie = grafico.series.push(am5xy.LineSeries.new(raiz, {
      name: dados.nome,
      xAxis: eixoX,
      yAxis: eixoY,
      valueXField: 'data',
      valueYField: 'valor',
      stroke: cor,
      fill: cor,
      connect: false,
      tooltip,
    }))

    serie.strokes.template.setAll({ strokeWidth: 2 })
    serie.bullets.push(() => am5.Bullet.new(raiz, {
      sprite: am5.Circle.new(raiz, { radius: 4, fill: cor }),
    }))
    serie.data.setAll(dados.pontos)
  }

  const cursor = grafico.set('cursor', am5xy.XYCursor.new(raiz, { behavior: 'none' }))

  cursor.events.on('cursormoved', ({ point }) => {
    const area = grafico.plotContainer
    const altura = area.height()
    const pertoDaBase = altura - area.toLocal(point).y <= 8
    let maisProximo = null
    let menorDistancia = Infinity

    for (const serie of grafico.series.values) {
      if (serie.isHidden() || serie.isHiding()) continue

      const mouse = serie.toLocal(point)
      for (const [indice, item] of serie.dataItems.entries()) {
        const coordenada = item.get('point')
        if (item.get('valueY') == null || !coordenada || !grafico.inPlot(coordenada)) continue

        const dx = mouse.x - coordenada.x
        const distancia = pertoDaBase ? Math.abs(dx) : Math.hypot(dx, mouse.y - coordenada.y)
        if (distancia < menorDistancia) {
          menorDistancia = distancia
          maisProximo = { serie, indice }
        }
      }
    }

    for (const serie of grafico.series.values) {
      const mostrar = maisProximo && (pertoDaBase || serie === maisProximo.serie)
      const item = mostrar ? serie.dataItems[maisProximo.indice] : undefined
      serie.showDataItemTooltip(item)
      if (pertoDaBase && item?.get('valueY') != null) {
        const ponto = item.get('point')
        if (ponto) {
          const base = area.toGlobal({ x: 0, y: altura - 1 })
          const posicao = serie.toGlobal(ponto)
          serie.get('tooltip').set('pointTo', { x: posicao.x, y: base.y })
        }
      }
    }

    if (maisProximo) {
      const item = maisProximo.serie.dataItems[maisProximo.indice]
      const data = raiz.dateFormatter.format(new Date(item.get('valueX')), eixoX.get('tooltipDateFormat'))
      eixoX.get('tooltip').label.set('text', data)
    }
  })

  cursor.events.on('cursorhidden', () => {
    grafico.series.each((serie) => serie.hideTooltip())
  })

  const legenda = grafico.children.push(am5.Legend.new(raiz, {
    centerX: am5.p50,
    x: am5.p50,
    useDefaultMarker: true,
  }))

  legenda.data.setAll(grafico.series.values)

  raiz.events.once('frameended', () => emit('pronto'))
})
</script>

<template>
  <div
    v-if="temDados"
    ref="areaGrafico"
    class="area-grafico"
    role="region"
    aria-label="Evolução dos chamados no período selecionado"
  ></div>
  <p v-else class="hd:py-8 hd:text-center hd:text-slate-600">
    Nenhum dado para este indicador no período.
  </p>
</template>

<style scoped>
.area-grafico {
  width: 100%;
  height: 370px;
  margin-top: 12px;
}
</style>
