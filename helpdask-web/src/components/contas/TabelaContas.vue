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
import { computed, markRaw, ref, shallowRef } from 'vue'
import { ChevronLeft, ChevronRight } from 'lucide-vue-next'
import { useRouter } from 'vue-router'
import AcaoDetalhesConta from './AcaoDetalhesConta.vue'

ModuleRegistry.registerModules([
  ClientSideRowModelModule,
  LocaleModule,
  PaginationModule,
  TextFilterModule,
])

defineProps({
  contas: { type: Array, required: true },
})

const router = useRouter()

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
    cellClass: 'nome-conta',
  },
  {
    field: 'email',
    headerName: 'E-mail',
    minWidth: 230,
    flex: 1.7,
    cellClass: 'email-conta',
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
     colId: 'detalhes',
    headerName: 'Detalhes',
    width: 90,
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
    cellRenderer: markRaw(AcaoDetalhesConta),
  },
]

function obterIdLinha({ data }) {
  return String(data.id)
}

function abrirDetalhesComTeclado({ column, event, data }) {
  if (column?.getColId() !== 'detalhes' || event?.key !== 'Enter' || !data) return
  if (event.target?.closest?.('a')) return

  event.preventDefault()
  router.push({ name: 'conta-detalhes', params: { id: data.id } })
}

const apiGrade = shallowRef(null)
const tamanhoPagina = ref(20)
const paginaAtual = ref(1)
const totalPaginas = ref(1)
const total = ref(0)

const formatoNumero = new Intl.NumberFormat('pt-BR')

const faixaContas = computed(() => {
  if (!total.value) return 'Nenhuma conta encontrada'

  const inicio = (paginaAtual.value - 1) * tamanhoPagina.value + 1
  const fim = Math.min(paginaAtual.value * tamanhoPagina.value, total.value)
  const faixa = inicio === fim
    ? formatoNumero.format(fim)
    : `${formatoNumero.format(inicio)}–${formatoNumero.format(fim)}`
  const unidade = total.value === 1 ? 'conta' : 'contas'

  return `${faixa} de ${formatoNumero.format(total.value)} ${unidade}`
})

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
  <section class="contas-painel" aria-label="Tabela de contas">
    <AgGridVue
      class="hd:w-full"
      dom-layout="autoHeight"
      :theme="tema"
      :locale-text="AG_GRID_LOCALE_PT_BR"
      :row-data="contas"
      :column-defs="colunas"
      :default-col-def="colunaPadrao"
      :get-row-id="obterIdLinha"
      :pagination="true"
      :pagination-page-size="20"
      :suppress-pagination-panel="true"
      @grid-ready="sincronizarPaginacao"
      @pagination-changed="sincronizarPaginacao"
      @cell-key-down="abrirDetalhesComTeclado"
      :enable-cell-text-selection="true"
      :ensure-dom-order="true"
    />

    <nav v-if="apiGrade" class="contas-rodape" aria-label="Paginação de contas">
      <span class="contas-faixa" aria-live="polite">{{ faixaContas }}</span>

      <div v-if="total > 0" class="contas-controles">
        <label class="contas-por-pagina">
          Por página
          <select :value="tamanhoPagina" @change="alterarTamanhoPagina">
            <option :value="10">10</option>
            <option :value="20">20</option>
            <option :value="50">50</option>
          </select>
        </label>

        <div class="contas-paginacao">
          <button type="button" aria-label="Página anterior" title="Página anterior"
            :disabled="paginaAtual <= 1" @click="apiGrade?.paginationGoToPreviousPage()">
            <ChevronLeft :size="18" aria-hidden="true" />
          </button>

          <span>Página {{ paginaAtual }} de {{ totalPaginas }}</span>

          <button type="button" aria-label="Próxima página" title="Próxima página"
            :disabled="paginaAtual >= totalPaginas" @click="apiGrade?.paginationGoToNextPage()">
            <ChevronRight :size="18" aria-hidden="true" />
          </button>
        </div>
      </div>
    </nav>
  </section>
</template>

<style scoped>
.contas-painel {
  min-width: 0;
  margin-top: 18px;
  border: 1px solid #d7e2ed;
  border-radius: 10px;
  background: white;
}

.contas-painel :deep(.ag-root-wrapper) {
  border: 0;
  border-radius: 9px 9px 0 0;
}

.contas-painel :deep(.nome-conta) {
  color: #0f172a;
  font-weight: 600;
}

.contas-painel :deep(.email-conta) {
  color: #496073;
}

.contas-rodape {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 9px 14px;
  padding: 10px 15px;
  border-top: 1px solid #d7e2ed;
  border-radius: 0 0 9px 9px;
  background: #f5f8fc;
  color: #496073;
  font-size: 13px;
  font-variant-numeric: tabular-nums;
}

.contas-faixa {
  font-weight: 700;
}

.contas-controles,
.contas-por-pagina,
.contas-paginacao {
  display: flex;
  align-items: center;
  gap: 7px;
}

.contas-controles {
  flex-wrap: wrap;
  gap: 8px 17px;
}

.contas-por-pagina select,
.contas-paginacao button {
  height: 32px;
  border: 1px solid #ccd9e5;
  border-radius: 6px;
  background: white;
  color: #174e8e;
  font: inherit;
}

.contas-por-pagina select {
  padding-inline: 7px;
}

.contas-paginacao button {
  display: grid;
  width: 32px;
  place-items: center;
  padding: 0;
  cursor: pointer;
}

.contas-paginacao button:hover:not(:disabled) {
  background: #eaf2fc;
}

.contas-paginacao button:disabled {
  background: #eef2f6;
  color: #8797a8;
  cursor: default;
}

@media (max-width: 480px) {
  .contas-rodape {
    padding-inline: 10px;
  }

  .contas-controles {
    width: 100%;
    justify-content: space-between;
  }
}
</style>
