<script setup>
import { AgGridVue } from 'ag-grid-vue3'
import {
  ClientSideRowModelModule,
  LocaleModule,
  ModuleRegistry,
  PaginationModule,
  PaginationPageNumbersModule,
  TextFilterModule,
  themeQuartz,
} from 'ag-grid-community'
import { AG_GRID_LOCALE_PT_BR } from '@ag-grid-community/locale'
import { markRaw } from 'vue'
import AcaoEditarConta from './AcaoEditarConta.vue'

ModuleRegistry.registerModules([
  ClientSideRowModelModule,
  LocaleModule,
  PaginationModule,
  PaginationPageNumbersModule,
  TextFilterModule,
])

defineProps({
  contas: { type: Array, required: true },
  podeAdministrar: { type: Boolean, default: false },
})

const emitir = defineEmits(['editar'])

const nomesDosPerfis = {
  AdministradorPrincipal: 'Administrador Principal',
  AdministradorTI: 'Administrador de TI',
  Funcionario: 'Funcionário',
}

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
  headerHeight: 48,
  rowHeight: 48,
  cellHorizontalPadding: 16,
  columnBorder: false,
  headerColumnBorder: false,
  wrapperBorderRadius: 10,
})

const colunaPadrao = {
  sortable: true,
  filter: 'agTextColumnFilter',
  resizable: true,
  flex: 1,
}

const colunas = [
  {
    field: 'nomeCompleto',
    headerName: 'Nome',
    minWidth: 180,
    flex: 1.4,
  },
  {
    field: 'email',
    headerName: 'E-mail',
    minWidth: 230,
    flex: 1.7,
  },
  {
    colId: 'status',
    headerName: 'Status',
    minWidth: 110,
    valueGetter: ({ data }) => data?.ativa ? 'Ativa' : 'Desativada',
  },
  {
    colId: 'setor',
    headerName: 'Setor',
    minWidth: 135,
    valueGetter: ({ data }) => data?.setor || 'Sem setor',
  },
  {
    colId: 'perfil',
    headerName: 'Perfil',
    minWidth: 185,
    valueGetter: ({ data }) =>
      (data?.perfis ?? [])
        .map((perfil) => nomesDosPerfis[perfil] ?? perfil)
        .join(', ') || '—',
  },
  {
    colId: 'acoes',
    headerName: 'Ações',
    width: 120,
    minWidth: 120,
    flex: 0,
    sortable: false,
    filter: false,
    resizable: false,
    cellRenderer: markRaw(AcaoEditarConta),
    cellRendererParams: {
      editar: (conta) => emitir('editar', conta),
    },
  },
]

const colunasConsulta = colunas.filter((coluna) => coluna.colId !== 'acoes')

function obterIdLinha({ data }) {
  return String(data.id)
}
</script>

<template>
  <section class="hd:mt-5" aria-label="Tabela de contas">
    <AgGridVue
      class="hd:w-full"
      dom-layout="autoHeight"
      :theme="tema"
      :locale-text="AG_GRID_LOCALE_PT_BR"
      :row-data="contas"
      :column-defs="podeAdministrar ? colunas : colunasConsulta"
      :default-col-def="colunaPadrao"
      :get-row-id="obterIdLinha"
      :pagination="true"
      :pagination-page-size="20"
      :pagination-page-size-selector="[10, 20, 50]"
      :enable-cell-text-selection="true"
      :ensure-dom-order="true"
    />
  </section>
</template>
