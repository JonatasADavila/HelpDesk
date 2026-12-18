<script setup>
import { computed, ref, watchPostEffect } from 'vue'
import * as am5 from '@amcharts/amcharts5'
import * as am5percent from '@amcharts/amcharts5/percent'
import portugues from '@amcharts/amcharts5/locales/pt_BR'

const props = defineProps({
  fatias: { type: Array, required: true },
})

const areaAmCharts = ref(null)
const areaReserva = ref(null)
const amChartsPronto = ref(false)
const fatiaReserva = ref(null)

const percentual = new Intl.NumberFormat('pt-BR', {
  style: 'percent',
  maximumFractionDigits: 1,
})

const segmentos = computed(() => {
  const total = props.fatias.reduce((soma, fatia) => soma + fatia.total, 0)
  if (!total) return []

  let acumulado = 0

  return props.fatias.map(fatia => {
    const proporcao = fatia.total / total
    const comprimento = proporcao * 100
    const inicio = acumulado
    acumulado += comprimento

    return {
      ...fatia,
      comprimento,
      inicio,
      rotulo: `${fatia.nome} · ${fatia.total} (${percentual.format(proporcao)})`,
    }
  })
})

watchPostEffect((limpar) => {
  const area = areaAmCharts.value
  const fatias = segmentos.value
  amChartsPronto.value = false
  fatiaReserva.value = null

  if (!area || !areaReserva.value || !fatias.length || !am5.SVGRenderer) return
  if (fatias.some(fatia => !/^#[0-9a-f]{6}$/i.test(fatia.cor))) return

  const root = am5.Root.new(area, { renderer: am5.SVGRenderer })
  root.locale = portugues
  root.autoResize = false

  const grafico = root.container.children.push(am5percent.PieChart.new(root, {
    startAngle: -90,
    endAngle: 270,
  }))

  const serie = grafico.series.push(am5percent.PieSeries.new(root, {
    categoryField: 'nome',
    valueField: 'total',
    fillField: 'preenchimento',
    alignLabels: false,
  }))

  serie.labels.template.set('forceHidden', true)
  serie.ticks.template.set('forceHidden', true)
  const balao = am5.Tooltip.new(root, {
  pointerOrientation: 'down',
  animationDuration: 0,
})

balao.label.setAll({
  fontSize: 14,
  paddingTop: 3,
  paddingBottom: 3,
  paddingLeft: 7,
  paddingRight: 7,
  oversizedBehavior: 'truncate',
})

balao.get('background').setAll({ pointerLength: 3, pointerBaseWidth: 8 })

serie.slices.template.setAll({
  toggleKey: 'none',
  tooltip: balao,
  tooltipText: '{rotulo}',
  tooltipPosition: 'fixed',
  tooltipX: 0,
})

serie.slices.template.adapters.add('tooltipY', () => area.clientHeight / 2 - 4)
  serie.data.setAll(fatias.map(fatia => ({
    ...fatia,
    preenchimento: am5.color(fatia.cor),
  })))

// Mostra o amCharts quando as fatias já estiverem desenhadas.
let precisaValidar = true

root.events.on('frameended', () => {
  if (!precisaValidar) return

  let fatiasDesenhadas = 0
  for (const caminho of area.querySelectorAll('svg path[fill][d*="A"]')) {
    if (!caminho.getAttribute('d').trimEnd().endsWith('Z')) continue

    const { fill, fillOpacity } = getComputedStyle(caminho)
    const transparente = fill === 'transparent' || fill.endsWith(', 0)')
    if (fill === 'none' || transparente || Number(fillOpacity) === 0) continue

    const { width, height } = caminho.getBBox()
    if (width > 0 && height > 0) fatiasDesenhadas++
  }

  precisaValidar = fatiasDesenhadas < fatias.length
  amChartsPronto.value = !precisaValidar
  if (amChartsPronto.value) fatiaReserva.value = null
})

  const redimensionar = () => {
    const { width, height } = area.getBoundingClientRect()
    if (!width || !height) {
      amChartsPronto.value = false
      return
    }

    const escala = Math.min(width, height) / 218
    precisaValidar = true
    grafico.setAll({ width, height, radius: 97 * escala, innerRadius: 57 * escala })
    balao.label.set('maxWidth', Math.min(width - 12, 220))
    root.resize()
  }

  const observador = new ResizeObserver(redimensionar)
  observador.observe(area)

  limpar(() => {
    observador.disconnect()
    root.dispose()
  })

  redimensionar()
})
</script>

<template>
  <div
    ref="areaAmCharts"
    class="area-rosca"
    :class="{ 'area-rosca-oculta': !amChartsPronto }"
    :data-renderizador="amChartsPronto ? 'amcharts5' : 'reserva-svg'"
    aria-hidden="true"
  ></div>

  <svg
    ref="areaReserva"
    class="area-rosca"
    :class="{ 'area-rosca-oculta': amChartsPronto }"
    viewBox="0 0 218 218"
    aria-hidden="true"
  >
    <g transform="rotate(-90 109 109)">
      <circle
        v-for="fatia in segmentos"
        :key="fatia.id"
        cx="109"
        cy="109"
        r="77"
        pathLength="100"
        fill="none"
        :stroke="fatia.cor"
        stroke-width="40"
        :stroke-dasharray="fatia.comprimento + ' ' + (100 - fatia.comprimento)"
        :stroke-dashoffset="-fatia.inicio"
        @pointerenter="fatiaReserva = fatia"
        @pointerleave="fatiaReserva = null"
      />
    </g>
  </svg>
  <div
    v-if="!amChartsPronto && fatiaReserva"
    class="balao-reserva"
    :style="{ '--cor-fatia': fatiaReserva.cor }"
    aria-hidden="true"
  >
    {{ fatiaReserva.rotulo }}
  </div>
</template>

<style scoped>
.area-rosca {
  position: absolute;
  inset: 0;
  display: block;
  width: 100%;
  height: 100%;
}

.area-rosca-oculta {
  visibility: hidden;
  pointer-events: none;
}

.balao-reserva {
  position: absolute;
  bottom: 4px;
  left: 50%;
  z-index: 1;
  transform: translateX(-50%);
  box-sizing: border-box;
  width: max-content;
  max-width: calc(100% - 16px);
  padding: 5px 9px;
  border-radius: 5px;
  background: color-mix(in srgb, var(--cor-fatia) 35%, white);
  color: #0f172a;
  font-size: 14px;
  line-height: 1.3;
  text-align: center;
  overflow-wrap: anywhere;
  pointer-events: none;
}
</style>
