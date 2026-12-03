<script setup>
import { computed, markRaw } from 'vue'
import { useRouter } from 'vue-router'
import { AgGridVue } from 'ag-grid-vue3'
import {
  CellStyleModule,
  ClientSideRowModelModule,
  LocaleModule,
  ModuleRegistry,
  PaginationModule,
  PaginationPageNumbersModule,
  TextFilterModule,
  TooltipModule,
  ValidationModule,
  themeQuartz,
} from 'ag-grid-community'
import { AG_GRID_LOCALE_PT_BR } from '@ag-grid-community/locale'
import { nomeSituacao } from '../../utils/situacaoChamado'
import { formatarData } from '../../utils/formatarData'
import AcaoDetalhesChamado from './AcaoDetalhesChamado.vue'
import CelulaChamado from './CelulaChamado.vue'

ModuleRegistry.registerModules([
  ClientSideRowModelModule,
  TextFilterModule,
  PaginationModule,
  PaginationPageNumbersModule,
  CellStyleModule,
  TooltipModule,
  LocaleModule,
])

if (import.meta.env.DEV) {
  ModuleRegistry.registerModules([ValidationModule])
}

const props = defineProps({
  chamados: {
    type: Array,
    required: true,
  },
  visao: {
    type: String,
    required: true,
  },
})

const router = useRouter()
const contexto = computed(() => ({ visao: props.visao }))
const renderizador = markRaw(CelulaChamado)

const tema = themeQuartz.withParams({
  accentColor: 'var(--cor-primaria)',
  backgroundColor: '#fff',
  foregroundColor: '#334155',
  headerBackgroundColor: '#f8fafc',
  borderColor: '#dbe4ed',
  rowHoverColor: '#eff6ff',
  fontFamily: 'Arial, sans-serif',
  fontSize: 14,
  headerFontSize: 13,
  headerFontWeight: 600,
  rowHeight: 70,
  headerHeight: 48,
  cellHorizontalPadding: 16,
  columnBorder: false,
  headerColumnBorder: false,
  wrapperBorderRadius: 10,
})

const colunaPadrao = {
  sortable: true,
  filter: 'agTextColumnFilter',
  floatingFilter: false,
  suppressHeaderFilterButton: false,
  resizable: true,
  editable: false,
  minWidth: 140,
  flex: 1,
  wrapHeaderText: true,
  autoHeaderHeight: true,
}

const nomesPrioridade = {
  1: 'Baixa',
  2: 'Média',
  3: 'Alta',
  4: 'Crítica',
}

function nomePrioridade(valor) {
  if (valor == null) return 'A classificar'

  return nomesPrioridade[valor] ?? 'Não reconhecida'
}

function obterIdLinha(parametros) {
  return String(parametros.data.id)
}

function compararDatas(primeira, segunda) {
  return (Date.parse(primeira) || 0) - (Date.parse(segunda) || 0)
}

function abrirDetalhesComTeclado(evento) {
  if (
    !['titulo', 'detalhes'].includes(evento.column?.getColId()) ||
    evento.event?.key !== 'Enter' ||
    !evento.data
  ) {
    return
  }

  if (evento.event.target?.closest?.('a')) return

  evento.event.preventDefault()

  router.push({
    name: 'chamado-detalhes',
    params: { id: evento.data.id },
    query: { visao: props.visao },
  })
}

const colunas = computed(() => [
  {
    field: 'titulo',
    valueGetter: ({ data }) => ({
      titulo: data?.titulo ?? '',
      mensagensNaoLidas: data?.mensagensNaoLidas ?? 0,
    }),
    equals: (anterior, atual) =>
      anterior?.titulo === atual?.titulo &&
      anterior?.mensagensNaoLidas === atual?.mensagensNaoLidas,
    comparator: (a, b) =>
      (a?.titulo ?? '').localeCompare(b?.tutlo ?? '', 'pt-BR'),
    headerName: 'Chamado',
    minWidth: 260,
    flex: 2.4,
    cellClass: 'celula-personalizada',
    cellRenderer: renderizador,
    context: { tipo: 'chamado' },
    tooltip: (p) => p.data?.titulo ?? '',
    filterValueGetter: (p) =>
      `${p.data?.numeroExibicao ?? ''} ${p.data?.titulo ?? ''}`,
  },
  {
    field: 'solicitanteNome',
    headerName: 'Solicitante',
    minWidth: 150,
    flex: 1.2,
    valueGetter: (p) =>
      p.data?.solicitanteNome || 'Não identificado',
    tooltip: (p) => p.value ?? '',
  },
  {
    field: 'setorNome',
    headerName: 'Setor',
    minWidth: 115,
    valueGetter: (p) =>
      p.data?.setorNome || 'Não informado',
    tooltip: (p) => p.value ?? '',
  },
  {
    colId: 'categoriaNome',
    headerName: 'Categoria',
    minWidth: 145,
    valueGetter: ({ data }) => data?.categoriaNome || 'Sem categoria',
  },
  {
    field: 'situacao',
    headerName: 'Situação',
    minWidth: 190,
    flex: 1.25,
    cellDataType: false,
    cellClass: 'celula-personalizada',
    cellRenderer: renderizador,
    context: { tipo: 'situacao' },
    valueFormatter: (p) => nomeSituacao(p.value),
    filterValueGetter: (p) => nomeSituacao(p.data?.situacao),
    tooltip: (p) => nomeSituacao(p.value),
  },
  {
    field: 'prioridade',
    headerName: 'Prioridade',
    minWidth: 145,
    cellDataType: false,
    cellClass: 'celula-personalizada',
    cellRenderer: renderizador,
    context: { tipo: 'prioridade' },
    valueFormatter: (p) => nomePrioridade(p.value),
    filterValueGetter: (p) => nomePrioridade(p.data?.prioridade),
    tooltip: (p) => nomePrioridade(p.value),
  },
  {
    field: 'responsavelNome',
    headerName: 'Responsável',
    minWidth: 190,
    flex: 1.2,
    cellClass: 'celula-personalizada',
    cellRenderer: renderizador,
    context: { tipo: 'responsavel' },
    valueGetter: (p) =>
      p.data?.responsavelNome?.trim() ||
      (p.data?.possuiResponsavel ? 'Nome não informado' : 'Não atribuído'),
    tooltip: (p) => p.valeu ?? '',
  },
  {
    field: 'dataAbertura',
    headerName: 'Abertura',
    minWidth: 165,
    flex: 1.15,
    valueFormatter: (p) => formatarData(p.value),
    filterValueGetter: (p) => formatarData(p.data?.dataAbertura),
    comparator: compararDatas,
  },
  {
    colId: 'detalhes',
    headerName: 'Detalhes',
    width: 90,
    minWidth: 90,
    maxWidth: 90,
    flex: 0,
    pinned: 'right',
    sortable: false,
    filter: false,
    resizable: false,
    suppressMovable: true,
    cellStyle: {
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'center',
      padding: '0',
    },
    cellRenderer: markRaw(AcaoDetalhesChamado),
  },
])
</script>

<template>
  <section class="tabela-chamados" aria-label="Tabela de chamados">
    <AgGridVue
      class="grade"
      dom-layout="autoHeight"
      :theme="tema"
      :context="contexto"
      :locale-text="AG_GRID_LOCALE_PT_BR"
      :row-data="chamados"
      :column-defs="colunas"
      :default-col-def="colunaPadrao"
      :get-row-id="obterIdLinha"
      :pagination="true"
      :pagination-page-size="20"
      :pagination-page-size-selector="[10, 20, 50]"
      :enable-cell-text-selection="true"
      :ensure-dom-order="true"
      @cell-key-down="abrirDetalhesComTeclado"
    />
  </section>
</template>

<style scoped>
.tabela-chamados {
  margin-top: 20px;
}

.grade {
  width: 100%;
}

:deep(.celula-personalizada) {
  line-height: normal;
}

:deep(.celula-personalizada .ag-cell-wrapper),
:deep(.celula-personalizada .ag-cell-value) {
  display: flex;
  align-items: center;
  width: 100%;
  height: 100%;
  min-width: 0;
}

:deep(.ag-cell[col-id='detalhes']) {
  line-height: normal;
}

:deep(.ag-cell[col-id='detalhes'] .ag-cell-wrapper),
:deep(.ag-cell[col-id='detalhes'] .ag-cell-value) {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 100%;
  height: 100%;
}

:deep(.ag-cell[col-id='detalhes'] svg) {
  display: block;
}

:deep(.ag-body-horizontal-scroll-viewport) {
  scrollbar-color: #c4cdd6 #f4f6f8;
}
</style>
