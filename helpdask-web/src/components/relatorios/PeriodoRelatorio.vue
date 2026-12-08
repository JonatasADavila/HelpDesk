<script setup>
import { computed, onBeforeUnmount, ref } from 'vue'
import { CalendarDays } from 'lucide-vue-next'
import flatpickr from 'flatpickr'
import { Portuguese } from 'flatpickr/dist/l10n/pt.js'
import 'flatpickr/dist/flatpickr.css'

const inicio = defineModel('inicio', { type: String, default: '' })
const fim = defineModel('fim', { type: String, default: '' })
const emitir = defineEmits(['aplicado'])

const dialogo = ref(null)
const campo = ref(null)
const areaCalendario = ref(null)
const rascunho = ref([])
let calendario = null

const formatoBrasilia = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'America/Sao_Paulo',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
})

function dataIso(data) {
  return data.toISOString().slice(0, 10)
}

function voltarDias(hoje, dias) {
  const data = new Date(`${hoje}T00:00:00Z`)
  data.setUTCDate(data.getUTCDate() - dias)
  return dataIso(data)
}

function formatarDia(data) {
  return data.split('-').reverse().join('/')
}

const textoPeriodo = computed(() =>
  inicio.value && fim.value
    ? `${formatarDia(inicio.value)} a ${formatarDia(fim.value)}`
    : 'Selecionar período',
)

const atalhos = ref([])

function montarAtalhos(hoje) {
  const [ano, mes] = hoje.split('-').map(Number)
  const ontem = voltarDias(hoje, 1)

  return [
    { nome: 'Hoje', datas: [hoje, hoje] },
    { nome: 'Ontem', datas: [ontem, ontem] },
    { nome: 'Últimos 7 dias', datas: [voltarDias(hoje, 6), hoje] },
    { nome: 'Últimos 30 dias', datas: [voltarDias(hoje, 29), hoje] },
    { nome: 'Mês atual', datas: [`${hoje.slice(0, 7)}-01`, hoje] },
    {
      nome: 'Mês passado',
      datas: [
        dataIso(new Date(Date.UTC(ano, mes - 2, 1))),
        dataIso(new Date(Date.UTC(ano, mes - 1, 0))),
      ],
    },
    { nome: 'Ano atual', datas: [`${ano}-01-01`, hoje] },
    { nome: 'Ano passado', datas: [`${ano - 1}-01-01`, `${ano - 1}-12-31`] },
  ]
}

const periodoMuitoLongo = computed(() => {
  const [de, ate] = rascunho.value
  if (!de || !ate) return false

  return (Date.parse(ate) - Date.parse(de)) / 86_400_000 >= 366
})

function abrir() {
  const hoje = formatoBrasilia.format(new Date())
  const quantidadeMeses = window.matchMedia('(min-width: 840px)').matches ? 2 : 1

  atalhos.value = montarAtalhos(hoje)
  dialogo.value.showModal()

  if (!calendario) {
    calendario = flatpickr(campo.value, {
      mode: 'range',
      inline: true,
      appendTo: areaCalendario.value,
      locale: Portuguese,
      dateFormat: 'Y-m-d',
      maxDate: hoje,
      showMonths: quantidadeMeses,
      disableMobile: true,
      onChange(datas, _texto, instancia) {
        rascunho.value = datas.map((data) => instancia.formatDate(data, 'Y-m-d'))
      },
    })
  } else {
    calendario.set('maxDate', hoje)
    calendario.set('showMonths', quantidadeMeses)
  }

  const datas = inicio.value && fim.value ? [inicio.value, fim.value] : []
  calendario.setDate(datas, true, 'Y-m-d')
}

function selecionarAtalho(datas) {
  calendario?.setDate(datas, true, 'Y-m-d')
}

function fechar() {
  dialogo.value?.close()
}

function aplicar() {
  if (rascunho.value.length !== 2 || periodoMuitoLongo.value) return

  const [de, ate] = rascunho.value
  inicio.value = de
  fim.value = ate
  fechar()
  emitir('aplicado')
}

onBeforeUnmount(() => calendario?.destroy())
</script>

<template>
  <div class="periodo-relatorio">
    <span class="hd:text-sm hd:font-semibold">Período</span>
    <button type="button" class="botao-periodo" aria-haspopup="dialog" @click="abrir">
      <CalendarDays :size="17" aria-hidden="true" />
      {{ textoPeriodo }}
    </button>

    <dialog
      ref="dialogo"
      class="janela-periodo"
      aria-labelledby="titulo-seletor-periodo"
      @cancel.prevent="fechar"
    >
      <h2 id="titulo-seletor-periodo" class="hd:m-0 hd:mb-4 hd:text-lg hd:font-bold hd:text-titulo">
        Selecionar período
      </h2>

      <div class="corpo-periodo">
        <div class="atalhos-periodo" aria-label="Atalhos de período">
          <button
            v-for="atalho in atalhos"
            :key="atalho.nome"
            type="button"
            @click="selecionarAtalho(atalho.datas)"
          >
            {{ atalho.nome }}
          </button>
        </div>

        <div ref="areaCalendario" class="calendario-periodo">
          <input ref="campo" type="text" hidden />
        </div>
      </div>

      <p v-if="periodoMuitoLongo" role="alert" class="hd:mt-3 hd:text-sm hd:text-red-700">
        Selecione um período de até 366 dias.
      </p>

      <footer class="hd:mt-4 hd:flex hd:flex-wrap hd:items-center hd:justify-between hd:gap-3">
        <span aria-live="polite" class="hd:text-sm hd:text-slate-600">
          {{ rascunho.length === 2
            ? `${formatarDia(rascunho[0])} a ${formatarDia(rascunho[1])}`
            : 'Escolha o primeiro e o último dia.' }}
        </span>

        <div class="hd:flex hd:gap-2">
          <button type="button" class="botao-periodo" @click="fechar">Cancelar</button>
          <button
            type="button"
            class="hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-white hd:disabled:opacity-50"
            :disabled="rascunho.length !== 2 || periodoMuitoLongo"
            @click="aplicar"
          >
            Aplicar período
          </button>
        </div>
      </footer>
    </dialog>
  </div>
</template>

<style scoped>
.periodo-relatorio {
  display: grid;
  gap: 5px;
}

.botao-periodo {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 40px;
  padding: 8px 12px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  color: #1e3a8a;
  font: inherit;
  font-size: 13px;
  cursor: pointer;
}

.janela-periodo {
  box-sizing: border-box;
  width: max-content;
  max-width: calc(100% - 32px);
  max-height: 90dvh;
  margin: auto;
  padding: 20px;
  border: 1px solid #dbe4ed;
  border-radius: 14px;
  background: white;
}

.janela-periodo::backdrop {
  background: rgb(15 23 42 / 45%);
}

.corpo-periodo {
  display: grid;
  grid-template-columns: 130px minmax(0, 1fr);
  gap: 12px;
}

.atalhos-periodo {
  display: flex;
  flex-direction: column;
  gap: 3px;
}

.atalhos-periodo button {
  padding: 7px 8px;
  border: 0;
  border-radius: 6px;
  background: #f8fafc;
  color: #334155;
  text-align: left;
  font: inherit;
  font-size: 13px;
  cursor: pointer;
}

.atalhos-periodo button:hover {
  background: #dbeafe;
  color: #1e40af;
}

.calendario-periodo {
  min-width: 0;
  overflow-x: auto;
}

.calendario-periodo :deep(.flatpickr-calendar) {
  margin: 0 auto;
  box-shadow: none;
}

.calendario-periodo :deep(.flatpickr-day.inRange) {
  border-color: #dbeafe;
  border-radius: 0;
  background: #dbeafe;
  box-shadow: -5px 0 0 #dbeafe, 5px 0 0 #dbeafe;
  color: #1e3a8a;
}

.calendario-periodo :deep(.flatpickr-day.startRange),
.calendario-periodo :deep(.flatpickr-day.endRange) {
  border-color: #065dff;
  border-radius: 4px;
  background: #065dff;
  box-shadow: none;
  color: white;
}

@media (max-width: 839px) {
  .corpo-periodo {
    grid-template-columns: 1fr;
  }

  .atalhos-periodo {
    flex-direction: row;
    flex-wrap: wrap;
  }
}
</style>