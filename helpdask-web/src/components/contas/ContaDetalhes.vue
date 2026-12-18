<script setup>
import { computed, defineAsyncComponent, ref, watch } from 'vue'
import { RouterLink, useRouter } from 'vue-router'
import { ArrowLeft, Building2, ChevronLeft, ChevronRight, Mail, Pencil, Ticket } from 'lucide-vue-next'
import { corAvatar } from '../../utils/corAvatar'
import { obterIniciais } from '../../utils/iniciais'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { podeAdministrarContas } from '../../services/permissoes'
import EstatisticasConta from './EstatisticasConta.vue'
import PerifericosConta from './PerifericosConta.vue'

const TabelaChamados = defineAsyncComponent(() => import('../chamados/TabelaChamados.vue'))

const props = defineProps({
  id: { type: String, required: true },
  versao: { type: Number, required: true },
})
const emitir = defineEmits(['editar'])
const router = useRouter()
const conta = ref(null)
const chamados = ref(null)
const erro = ref('')
const carregando = ref(false)
const naoEncontrada = ref(false)
const tentativa = ref(0)
const abas = [
  { id: 'chamados', nome: 'Chamados' },
  { id: 'estatisticas', nome: 'Estatísticas' },
  { id: 'perifericos', nome: 'Periféricos' },
]

const aba = ref('chamados')
const pagina = ref(1)
const tamanhoPagina = ref(20)

watch(() => props.id, () => {
  aba.value = 'chamados'
  pagina.value = 1
  tamanhoPagina.value = 20
}, { flush: 'sync' })

const faixaChamados = computed(() => {
  const lista = chamados.value
  if (!lista?.itens.length) return ''

  const primeiro = (lista.pagina - 1) * lista.tamanhoPagina + 1
  const ultimo = primeiro + lista.itens.length - 1
  const rotulo = lista.total === 1 ? 'chamado' : 'chamados'
  return `${primeiro}–${ultimo} de ${lista.total} ${rotulo}`
})

function alterarTamanhoPagina(evento) {
  tamanhoPagina.value = Number(evento.target.value)
  pagina.value = 1
}

watch([() => props.id, pagina, tamanhoPagina, () => props.versao, tentativa], async ([id, numeroPagina, itensPorPagina], _anterior, aoLimpar) => {
  const controle = new AbortController()
  aoLimpar(() => controle.abort())

  if (conta.value?.id !== id) conta.value = null
  erro.value = ''
  naoEncontrada.value = false
  carregando.value = true

  const parametros = new URLSearchParams({
    solicitanteId: id,
    pagina: String(numeroPagina),
    tamanhoPagina: String(itensPorPagina),
  })

  try {
    const [perfil, lista] = await Promise.all([
      requisitarApi('/api/contas/' + encodeURIComponent(id), { signal: controle.signal }),
      requisitarApi('/api/chamados?' + parametros.toString(), { signal: controle.signal }),
    ])

    if (controle.signal.aborted) return

    if (perfil.status === 404) {
      conta.value = null
      chamados.value = null
      naoEncontrada.value = true
      erro.value = 'Conta não encontrada.'
      return
    }

    if (perfil.status === 403 || lista.status === 403) {
      await router.replace({ name: 'chamados' })
      return
    }

    if (!perfil.ok || !lista.ok) {
      throw new Error('Falha ao consultar os detalhes da conta.')
    }

    const [dadosConta, dadosChamados] = await Promise.all([perfil.json(), lista.json()])
    if (!controle.signal.aborted) {
      conta.value = dadosConta
      chamados.value = dadosChamados
    }
  } catch (falha) {
    if (controle.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar os detalhes da conta.'
  } finally {
    if (!controle.signal.aborted) carregando.value = false
  }
}, { immediate: true })
</script>

<template>
  <div>
    <RouterLink
      :to="{ name: 'contas' }"
      class="hd:mb-5 hd:inline-flex hd:items-center hd:gap-2 hd:text-sm hd:font-semibold hd:text-marca hd:no-underline hd:hover:underline"
    >
      <ArrowLeft :size="18" aria-hidden="true" />
      Voltar para contas
    </RouterLink>

    <div v-if="erro" role="alert" class="hd:rounded-xl hd:bg-white hd:p-5">
      <p class="hd:mt-0 hd:text-red-700">{{ erro }}</p>
      <button v-if="!naoEncontrada" type="button" class="botao-pagina" @click="tentativa++">
        Tentar novamente
      </button>
    </div>
    <p v-else-if="!conta" role="status">Carregando conta...</p>

    <template v-else>
            <header class="perfil-conta">
        <div class="perfil-identidade">
          <span
            aria-hidden="true"
            class="hd:grid hd:size-13 hd:shrink-0 hd:place-items-center hd:rounded-xl hd:text-lg hd:font-bold"
            :style="corAvatar(conta.nomeCompleto)"
          >
            {{ obterIniciais(conta.nomeCompleto) }}
          </span>

          <div class="hd:min-w-0">
            <h1 class="hd:m-0 hd:text-xl hd:font-bold hd:[overflow-wrap:anywhere]">
              {{ conta.nomeCompleto }}
            </h1>
            <span
              class="hd:mt-2 hd:inline-flex hd:items-center hd:gap-1.5 hd:rounded-full hd:px-2.5 hd:py-0.5 hd:text-xs hd:font-semibold"
              :class="conta.ativa ? 'hd:bg-emerald-100 hd:text-emerald-800' : 'hd:bg-slate-200 hd:text-slate-700'"
            >
              <span class="hd:size-1.5 hd:rounded-full hd:bg-current" aria-hidden="true"></span>
              {{ conta.ativa ? 'Ativa' : 'Desativada' }}
            </span>
          </div>
        </div>

        <div class="perfil-dados">
          <dl class="perfil-campos">
            <div class="perfil-campo">
              <dt><Mail :size="16" aria-hidden="true" /> E-mail</dt>
              <dd>{{ conta.email || 'Não informado' }}</dd>
            </div>

            <div class="perfil-campo">
              <dt><Building2 :size="16" aria-hidden="true" /> Setor</dt>
              <dd>{{ conta.setor || 'Sem setor' }}</dd>
            </div>
          </dl>

          <button
            v-if="podeAdministrarContas"
            type="button"
            class="hd:inline-flex hd:w-fit hd:shrink-0 hd:items-center hd:gap-2 hd:rounded-lg hd:border hd:border-solid hd:border-blue-200 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:font-semibold hd:text-marca hd:hover:bg-blue-50"
            @click="emitir('editar', conta)"
          >
            <Pencil :size="16" aria-hidden="true" />
            Editar conta
          </button>
        </div>
      </header>

      <nav aria-label="Detalhes da conta" class="abas-pasta-conta">
        <button
          v-for="opcao in abas"
          :key="opcao.id"
          type="button"
          :aria-pressed="aba === opcao.id"
          class="aba-pasta-conta"
          @click="aba = opcao.id"
        >
          {{ opcao.nome }}
        </button>
      </nav>

      <div class="painel-pasta-conta">
        <EstatisticasConta
          v-if="aba === 'estatisticas'"
          :key="id"
          :id="id"
          class="conteudo-pasta-conta"
        />
        <PerifericosConta
          v-else-if="aba === 'perifericos'"
          :key="id"
          :id="id"
          class="conteudo-pasta-conta"
        />

          <section v-else aria-labelledby="titulo-chamados-conta" class="conteudo-pasta-conta">
          <div class="hd:flex hd:flex-wrap hd:items-center hd:justify-between hd:gap-2">
            <h2 id="titulo-chamados-conta" class="hd:m-0 hd:inline-flex hd:items-center hd:gap-2 hd:text-lg hd:font-bold hd:text-titulo">
              <Ticket :size="20" aria-hidden="true" />
              Chamados abertos pela pessoa
            </h2>
            <span
              class="hd:rounded-full hd:bg-blue-100 hd:px-3 hd:py-1 hd:text-sm hd:font-semibold hd:text-blue-800"
              aria-live="polite"
            >
              {{ chamados.total }} {{ chamados.total === 1 ? 'chamado' : 'chamados' }}
            </span>
          </div>

          <div v-if="chamados.itens.length" class="chamados-conta-lista">
            <TabelaChamados :chamados="chamados.itens" visao="todos" />

            <nav class="chamados-conta-rodape" aria-label="Paginação dos chamados da conta" :aria-busy="carregando">
              <strong aria-live="polite">{{ faixaChamados }}</strong>

              <div class="chamados-conta-controles">
                <label class="chamados-conta-tamanho">
                  Por página
                  <select :value="tamanhoPagina" :disabled="carregando" @change="alterarTamanhoPagina">
                    <option :value="10">10</option>
                    <option :value="20">20</option>
                    <option :value="50">50</option>
                  </select>
                </label>

                <div class="chamados-conta-paginas">
                  <button
                    type="button"
                    aria-label="Página anterior"
                    title="Página anterior"
                    :disabled="carregando || chamados.pagina <= 1"
                    @click="pagina = chamados.pagina - 1"
                  >
                    <ChevronLeft :size="18" aria-hidden="true" />
                  </button>

                  <span>Página {{ chamados.pagina }} de {{ chamados.totalPaginas }}</span>

                  <button
                    type="button"
                    aria-label="Próxima página"
                    title="Próxima página"
                    :disabled="carregando || chamados.pagina >= chamados.totalPaginas"
                    @click="pagina = chamados.pagina + 1"
                  >
                    <ChevronRight :size="18" aria-hidden="true" />
                  </button>
                </div>
              </div>
            </nav>
          </div>
          <p v-else class="hd:text-slate-600">Esta pessoa ainda não abriu chamados.</p>  
        </section>
      </div>
    </template>
  </div>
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
.abas-pasta-conta {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  gap: 5px;
  margin: 20px 0 -1px;
}

.aba-pasta-conta {
  position: relative;
  padding: 9px 16px;
  border: 1px solid #cbd5e1;
  border-radius: 10px 16px 0 0;
  background: #e2eaf4;
  color: #334155;
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 150ms, color 150ms;
}

.aba-pasta-conta:hover {
  background: #eff6ff;
  color: #1d4ed8;
}

.aba-pasta-conta[aria-pressed='true'] {
  z-index: 1;
  padding-top: 12px;
  border-bottom-color: white;
  background: white;
  color: #1d4ed8;
  box-shadow: inset 0 3px #2563eb;
}

.aba-pasta-conta:focus-visible {
  outline: 2px solid #2563eb;
  outline-offset: -4px;
}

.painel-pasta-conta {
  min-width: 0;
  padding: 20px;
  border: 1px solid #cbd5e1;
  border-radius: 0 12px 12px;
  background: white;
}

.conteudo-pasta-conta {
  margin: 0;
  padding: 0;
  border: 0;
  border-radius: 0;
  background: transparent;
}

@media (max-width: 520px) {
  .abas-pasta-conta {
    gap: 3px;
  }

  .aba-pasta-conta {
    padding-inline: 10px;
    font-size: 13px;
  }

  .painel-pasta-conta {
    padding: 14px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .aba-pasta-conta {
    transition: none;
  }
}

.perfil-conta {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(0, 1.6fr);
  overflow: hidden;
  border: 1px solid #cbd5e1;
  border-radius: 14px;
  background: white;
}

.perfil-identidade,
.perfil-dados {
  display: flex;
  min-width: 0;
  align-items: center;
  gap: 16px;
  padding: 18px 20px;
}

.perfil-identidade {
  background: var(--cor-menu);
  color: white;
}

.perfil-dados {
  flex-wrap: wrap;
}

.perfil-campos {
  display: grid;
  flex: 1 1 280px;
  grid-template-columns: minmax(0, 1.5fr) minmax(0, 1fr);
  gap: 12px;
  min-width: 0;
  margin: 0;
}

.perfil-campo {
  min-width: 0;
  padding: 10px 12px;
  border-radius: 9px;
  background: #f1f5f9;
}

.perfil-campo dt {
  display: flex;
  align-items: center;
  gap: 6px;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.perfil-campo dd {
  margin: 5px 0 0;
  color: #0f172a;
  font-size: 14px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

@media (max-width: 1000px) {
  .perfil-conta {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 520px) {
  .perfil-identidade,
  .perfil-dados {
    padding: 14px;
  }

  .perfil-campos {
    grid-template-columns: minmax(0, 1fr);
  }
}

.chamados-conta-lista {
  min-width: 0;
  margin-top: 20px;
  border: 1px solid #d7e2ed;
  border-radius: 10px;
  background: #fff;
}

.chamados-conta-lista :deep(.tabela-chamados) {
  margin-top: 0;
}

.chamados-conta-lista :deep(.ag-root-wrapper) {
  border: 0;
  border-radius: 9px 9px 0 0;
}

.chamados-conta-rodape {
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

.chamados-conta-controles,
.chamados-conta-tamanho,
.chamados-conta-paginas {
  display: flex;
  align-items: center;
  gap: 7px;
}

.chamados-conta-controles {
  flex-wrap: wrap;
  gap: 8px 17px;
}

.chamados-conta-tamanho select,
.chamados-conta-paginas button {
  height: 32px;
  border: 1px solid #ccd9e5;
  border-radius: 6px;
  background: #fff;
  color: #174e8e;
  font: inherit;
}

.chamados-conta-tamanho select {
  padding-inline: 7px;
}

.chamados-conta-paginas button {
  display: grid;
  width: 32px;
  place-items: center;
  padding: 0;
  cursor: pointer;
}

.chamados-conta-paginas button:hover:not(:disabled) {
  background: #eaf2fc;
}

.chamados-conta-paginas button:disabled {
  background: #eef2f6;
  color: #8797a8;
  cursor: default;
}

@media (max-width: 480px) {
  .chamados-conta-rodape {
    padding-inline: 10px;
  }

  .chamados-conta-controles {
    width: 100%;
    justify-content: space-between;
  }
}
</style>
