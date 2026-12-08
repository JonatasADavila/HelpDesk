<script setup>
import { AgGridVue } from 'ag-grid-vue3'
import {
  ClientSideRowModelModule,
  LocaleModule,
  ModuleRegistry,
  PaginationModule,
  TextFilterModule,
  themeQuartz,
} from 'ag-grid-community'
import { AG_GRID_LOCALE_PT_BR } from '@ag-grid-community/locale'
import { markRaw, ref, shallowRef } from 'vue'
import AcaoEditarConta from './AcaoEditarConta.vue'

ModuleRegistry.registerModules([
  ClientSideRowModelModule,
  LocaleModule,
  PaginationModule,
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

const apiGrade = shallowRef(null)
const tamanhoPagina = ref(20)
const paginaAtual = ref(1)
const totalPaginas = ref(1)
const total = ref(0)

function sincronizarPaginacao({ api }) {
  apiGrade.value = api
  tamanhoPagina.value = api.paginationGetPageSize()
  paginaAtual.value = api.paginationGetCurrentPage() + 1
  totalPaginas.value = Math.max(1, api.paginationGetTotalPages())
  total.value = api.paginationGetRowCount()
}

function alterarTamanhoPagina(evento) {
  const api = apiGrade.value
  if (!api) return

  api.setGridOption('paginationPageSize', Number(evento.target.value))
  api.paginationGoToFirstPage()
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
      :suppress-pagination-panel="true"
      @grid-ready="sincronizarPaginacao"
      @pagination-changed="sincronizarPaginacao"
      :enable-cell-text-selection="true"
      :ensure-dom-order="true"
    />

    <nav
      v-if="total > 0"
      aria-label="Paginação de contas"
      class="hd:mt-4 hd:flex hd:flex-wrap hd:items-center hd:justify-between hd:gap-3 hd:text-sm"
    >
      <label class="hd:flex hd:items-center hd:gap-2">
        Por página
        <select
          :value="tamanhoPagina" @change="alterarTamanhoPagina"
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-2 hd:py-2"
        >
          <option :value="10">10</option>
          <option :value="20">20</option>
          <option :value="50">50</option>
        </select>
      </label>

      <div class="hd:flex hd:flex-wrap hd:items-center hd:gap-2">
        <button
          type="button"
          :disabled="paginaAtual <= 1"
          class="botao-pagina"
          @click="apiGrade?.paginationGoToPreviousPage()"
        >
          Anterior
        </button>

        <span aria-live="polite">
          Página {{ paginaAtual }} de {{ totalPaginas }} ·
          {{ total }} {{ total === 1 ? 'conta' : 'contas' }}
        </span>

        <button
          type="button"
          :disabled="paginaAtual >= totalPaginas"
          class="botao-pagina"
          @click="apiGrade?.paginationGoToNextPage()"
        >
          Próxima
        </button>
      </div>
    </nav>
  </section>
</template>

<style scoped>
.botao-pagina {
  padding: 8px 12px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  color: #334155;
}

.botao-pagina:disabled {
  opacity: 0.55;
}
</style>
