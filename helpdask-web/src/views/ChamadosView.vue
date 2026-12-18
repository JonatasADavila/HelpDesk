<script setup>
import { computed, onMounted, defineAsyncComponent, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ChevronLeft, ChevronRight, Plus, RefreshCw, Search } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../services/api'
import NovoChamadoDialog from '../components/chamados/NovoChamadoDialog.vue'
import {
  podeAbrirChamados,
  podeVerTodosOsChamados,
  resolverVisaoChamados,
} from '../services/permissoes'
import { acompanharListaChamados } from '../services/acompanharListaChamados'
import { usuarioAtual } from '../services/sessao'
import CarregamentoArea from '../components/ui/CarregamentoArea.vue'

const TabelaChamados = defineAsyncComponent(() =>
  import('../components/chamados/TabelaChamados.vue'),
)

const rota = useRoute()
const router = useRouter()

const chamados = ref([])
const carregando = ref(true)
const erro = ref('')
const titulo = ref('')
const descricao = ref('')
const categoriaChamadoId = ref('')
const arquivos = ref([])
const enviando = ref(false)
const sucessoEnvio = ref('')
const erroEnvio = ref('')
const formularioAberto = ref(false)
const busca = ref('')
const situacaoSelecionada = ref('')

const buscaAplicada = ref('')
const categoriaSelecionada = ref('')
const categorias = ref([])
const carregandoCategorias = ref(true)
const erroCategorias = ref('')
const paginaAtual = ref(1)
const tamanhoPagina = ref(20)
const total = ref(0)
const totalPaginas = ref(1)
const formatarNumero = new Intl.NumberFormat('pt-BR')

const faixaResultados = computed(() => {
  if (!total.value) return ''

  const inicio = (paginaAtual.value - 1) * tamanhoPagina.value + 1
  const fim = Math.min(paginaAtual.value * tamanhoPagina.value, total.value)
  const faixa = inicio === fim
    ? formatarNumero.format(fim)
    : `${formatarNumero.format(inicio)}–${formatarNumero.format(fim)}`
  const unidade = total.value === 1 ? 'chamado' : 'chamados'

  return `${faixa} de ${formatarNumero.format(total.value)} ${unidade}`
})
const controleCategorias = new AbortController()

const visaoAtual = computed(() =>
 resolverVisaoChamados(rota.query.visao),
)

const somenteMeus = computed(() => visaoAtual.value === 'meus')

const tituloLista = computed(() =>
  somenteMeus.value ? 'Meus chamados' : 'Todos os chamados',
)

let controleConsulta = null
let atualizacaoPendente = false

function abrirFormulario() {
  sucessoEnvio.value = ''
  erroEnvio.value = ''
  formularioAberto.value = true
}

function selecionarVisao(visao) {
  return router.push({
    name: 'chamados',
    query: { visao },
  })
}

async function carregarChamados(silenciosa = false, paginaSolicitada = paginaAtual.value) {
  if (silenciosa && controleConsulta) {
    atualizacaoPendente = true
    return
  }

  controleConsulta?.abort()
  atualizacaoPendente = false

  const controle = new AbortController()
  controleConsulta = controle

  if (!silenciosa) {
    carregando.value = true
    erro.value = ''
    chamados.value = []
  }

  try {
    const parametros = new URLSearchParams({
      meus: String(somenteMeus.value),
      pagina: String(paginaSolicitada),
      tamanhoPagina: String(tamanhoPagina.value),
    })

    if (buscaAplicada.value) parametros.set('busca', buscaAplicada.value)
    if (situacaoSelecionada.value) parametros.set('situacao', situacaoSelecionada.value)

    if (categoriaSelecionada.value !== '') {
      parametros.set('categoriaId', String(categoriaSelecionada.value))
    }

    const resposta = await requisitarApi(`/api/chamados?${parametros}`, {
      cache: 'no-store',
      signal: controle.signal,
    })

    if (controle.signal.aborted) return

    if (resposta.status === 403) {
      chamados.value = []
      erro.value = 'Sua conta não tem acesso a esta consulta.'
      return
    }

    if (!resposta.ok) {
      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (!controle.signal.aborted) {
      chamados.value = dados.itens
      paginaAtual.value = dados.pagina
      total.value = dados.total
      totalPaginas.value = dados.totalPaginas
      erro.value = ''
    }
  } catch (falha) {
    if (controle.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      atualizacaoPendente = false
      await router.replace({ name: 'login' })
      return
    }

    if (!silenciosa) {
      erro.value = 'Não foi possível carregar os chamados. Tente novamente.'
    }

    console.error('Erro ao consultar chamados:', falha)
  } finally {
    if (controleConsulta === controle && !controle.signal.aborted) {
      controleConsulta = null
      carregando.value = false

      if (atualizacaoPendente) {
        void carregarChamados(true)
      }
    }
  }
}

async function enviarChamado() {
  if (enviando.value || !podeAbrirChamados.value) return

  if (!categorias.value.some(categoria => categoria.id === categoriaChamadoId.value)) {
    erroEnvio.value = 'Selecione uma categoria para o chamado.'
    return
  }

  enviando.value = true
  sucessoEnvio.value = ''
  erroEnvio.value = ''

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
    })

    if (!respostaToken.ok) {
      throw new Error(`Não foi possível preparar o envio: HTTP ${respostaToken.status}`)
    }

    const { token } = await respostaToken.json()
    if (!token) {
      throw new Error('O servidor não retornou o token CSRF.')
    }

    const comAnexos = arquivos.value.length > 0
    const headers = { 'X-CSRF-TOKEN': token }
    let body

    if (comAnexos) {
      body = new FormData()
      body.append('titulo', titulo.value)
      body.append('descricao', descricao.value)
      body.append('categoriaId', String(categoriaChamadoId.value))

      for (const arquivo of arquivos.value) {
        body.append('arquivos', arquivo, arquivo.name)
      }
    } else {
      headers['Content-Type'] = 'application/json'
      body = JSON.stringify({
        titulo: titulo.value,
        descricao: descricao.value,
        categoriaId: categoriaChamadoId.value,
      })
    }

    const resposta = await requisitarApi(
      comAnexos ? '/api/chamados/com-anexos' : '/api/chamados',
      { method: 'POST', headers, body },
    )

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)

      if (resposta.status === 403) {
        erroEnvio.value = 'Sua conta não tem permissão para abrir chamados.'
      } else if (resposta.status === 400 && problema?.errors) {
        erroEnvio.value = Object.values(problema.errors).flat().join(' ')
      } else {
        erroEnvio.value = problema?.mensagem ||
          'Não foi possível concluir o envio. Confira a lista antes de tentar novamente.'
      }

      return
    }

    const criado = await resposta.json()

    formularioAberto.value = false
    sucessoEnvio.value = `Chamado nº ${criado.numeroPessoal} aberto com sucesso!`

    titulo.value = ''
    descricao.value = ''
    categoriaChamadoId.value = ''
    arquivos.value = []

    await router.push({
      name: 'chamado-detalhes',
      params: { id: criado.id },
      query: { visao: 'meus' },
    })
  } catch (falha) {
    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erroEnvio.value =
      'Não foi possível confirmar o envio. Atualize a lista antes de tentar novamente.'
    console.error('Erro ao enviar chamado:', falha)
  } finally {
    enviando.value = false
  }
}

watch(busca, (texto, _anterior, aoLimpar) => {
  const espera = setTimeout(() => {
    buscaAplicada.value = texto.trim()
  }, 300)

  aoLimpar(() => clearTimeout(espera))
})

watch(
  [visaoAtual, buscaAplicada, situacaoSelecionada, categoriaSelecionada, tamanhoPagina],
  () => carregarChamados(false, 1),
  { immediate: true },
)

async function carregarCategorias() {
  carregandoCategorias.value = true
  erroCategorias.value = ''

  try {
    const resposta = await requisitarApi('/api/chamados/categorias', {
      cache: 'no-store',
      signal: controleCategorias.signal,
    })

    if (!resposta.ok) throw new Error('Não foi possível carregar as categorias.')

    categorias.value = await resposta.json()
  } catch {
    if (!controleCategorias.signal.aborted) {
      erroCategorias.value = 'Não foi possível carregar as categorias.'
    }
  } finally {
    if (!controleCategorias.signal.aborted) carregandoCategorias.value = false
  }
}

onMounted(carregarCategorias)

watch(
  () => usuarioAtual.value?.email,
  (email, _emailAnterior, aoLimpar) => {
    if (!email) return

    const parar = acompanharListaChamados(() => carregarChamados(true))
    aoLimpar(parar)
  },
  { immediate: true },
  )

onBeforeUnmount(() => {
  controleConsulta?.abort()
  controleCategorias.abort()
})
</script>

<template>
  <main class="pagina-chamados">
    <header class="chamados-cabecalho">
      <h1>Chamados</h1>
      <button
        v-if="podeAbrirChamados"
        type="button"
        class="chamados-novo"
        @click="abrirFormulario"
      >
        <Plus :size="19" aria-hidden="true" />
        Novo chamado
      </button>
    </header>

    <NovoChamadoDialog
      v-if="podeAbrirChamados"
      v-model:titulo="titulo"
      v-model:descricao="descricao"
      v-model:arquivos="arquivos"
      v-model:categoria-id="categoriaChamadoId"
      :aberto="formularioAberto"
      :enviando="enviando"
      :erro="erroEnvio"
      :categorias="categorias"
      :carregando-categorias="carregandoCategorias"
      @enviar="enviarChamado"
      @fechar="formularioAberto = false"
      @tentar-categorias="carregarCategorias"

    />

    <p v-if="sucessoEnvio" role="status" class="chamados-mensagem chamados-sucesso">
      {{ sucessoEnvio }}
    </p>

    <section class="chamados-painel" aria-labelledby="titulo-lista">
      <h2 id="titulo-lista" class="hd:sr-only">{{ tituloLista }}</h2>

      <nav
        v-if="podeVerTodosOsChamados && podeAbrirChamados"
        class="chamados-abas"
        aria-label="Visão de chamados"
      >
        <button type="button" :aria-pressed="!somenteMeus" @click="selecionarVisao('todos')">
          Todos os chamados
        </button>
        <button type="button" :aria-pressed="somenteMeus" @click="selecionarVisao('meus')">
          Meus chamados
        </button>
      </nav>

      <div class="chamados-filtros" role="group" aria-label="Filtros de chamados">
        <div class="chamados-busca">
          <label for="busca-chamados" class="hd:sr-only">Buscar por título ou protocolo</label>
          <Search :size="17" aria-hidden="true" />
          <input
            id="busca-chamados"
            v-model="busca"
            type="search"
            maxlength="100"
            placeholder="Buscar por título ou protocolo"
          />
        </div>

        <label for="situacao-chamados" class="hd:sr-only">Filtrar por situação</label>
        <select id="situacao-chamados" v-model="situacaoSelecionada" class="chamados-filtro">
          <option value="">Todas as situações</option>
          <option value="1">Aberto</option>
          <option value="2">Em atendimento</option>
          <option value="3">Aguardando funcionário</option>
          <option value="4">Resolvido</option>
          <option value="5">Fechado</option>
        </select>

        <label for="categoria-chamados" class="hd:sr-only">Filtrar por categoria</label>
        <select id="categoria-chamados" v-model="categoriaSelecionada" class="chamados-filtro">
          <option value="">Todas as categorias</option>
          <option :value="0">Sem categoria</option>
          <option v-for="categoria in categorias" :key="categoria.id" :value="categoria.id">
            {{ categoria.nome }}
          </option>
        </select>

        <button
          type="button"
          :disabled="carregando"
          aria-label="Atualizar lista"
          title="Atualizar lista"
          class="chamados-atualizar"
          @click="carregarChamados()"
        >
          <RefreshCw :size="17" :class="{ 'hd:animate-spin': carregando }" aria-hidden="true" />
        </button>
      </div>

      <p v-if="erroCategorias" role="status" class="chamados-mensagem">
        {{ erroCategorias }}
      </p>

      <CarregamentoArea :ativo="carregando">
        <p v-if="!carregando && erro" role="alert" class="chamados-mensagem chamados-erro">
          {{ erro }}
        </p>
        <p v-else-if="!carregando && chamados.length === 0" role="status" class="chamados-mensagem">
          Nenhum chamado encontrado.
        </p>

        <TabelaChamados
          v-else-if="!carregando"
          :key="visaoAtual"
          :chamados="chamados"
          :visao="visaoAtual"
        />
      </CarregamentoArea>

      <nav v-if="total > 0 && !erro" class="chamados-rodape" aria-label="Paginação de chamados">
        <span class="chamados-faixa" aria-live="polite">
          {{ carregando ? 'Carregando chamados…' : faixaResultados }}
        </span>

        <div class="chamados-controles-pagina">
          <label class="chamados-por-pagina">
            Por página
            <select v-model.number="tamanhoPagina" :disabled="carregando">
              <option :value="10">10</option>
              <option :value="20">20</option>
              <option :value="50">50</option>
            </select>
          </label>

          <div class="chamados-navegacao-pagina">
            <button
              type="button"
              aria-label="Página anterior"
              title="Página anterior"
              :disabled="carregando || paginaAtual <= 1"
              @click="carregarChamados(false, paginaAtual - 1)"
            >
              <ChevronLeft :size="18" aria-hidden="true" />
            </button>

            <span>Página {{ paginaAtual }} de {{ totalPaginas }}</span>

            <button
              type="button"
              aria-label="Próxima página"
              title="Próxima página"
              :disabled="carregando || paginaAtual >= totalPaginas"
              @click="carregarChamados(false, paginaAtual + 1)"
            >
              <ChevronRight :size="18" aria-hidden="true" />
            </button>
          </div>
        </div>
      </nav>
    </section>
  </main>
</template>

<style scoped>
.pagina-chamados {
  --chamados-linha: #d7e2ed;
  --chamados-fundo: #f5f8fc;
  --chamados-azul: #174e8e;
  --chamados-texto: #182d40;
  --chamados-secundario: #496073;
  width: 100%;
  min-width: 0;
  padding: clamp(14px, 2.2vw, 32px);
  color: var(--chamados-texto);
}

.chamados-cabecalho {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 18px;
  padding: 17px 20px;
  border-radius: 10px;
  background: var(--cor-menu, #203342);
  color: white;
}

.chamados-cabecalho h1 {
  margin: 0;
  font-size: clamp(24px, 2.5vw, 31px);
  line-height: 1.1;
  letter-spacing: -0.035em;
}

.chamados-novo {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 40px;
  padding: 7px 13px;
  border: 1px solid transparent;
  border-radius: 6px;
  background: var(--cor-primaria, #065dff);
  color: white;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
}

.chamados-novo:hover {
  background: #1d4ed8;
}

.chamados-painel {
  min-width: 0;
  border: 1px solid var(--chamados-linha);
  border-radius: 10px;
  background: white;
}

.chamados-abas {
  display: flex;
  flex-wrap: wrap;
  gap: 7px;
  padding: 0 15px;
  border-bottom: 1px solid var(--chamados-linha);
}

.chamados-abas button {
  min-height: 44px;
  padding: 8px 11px 6px;
  border: 0;
  border-bottom: 2px solid transparent;
  background: none;
  color: var(--chamados-secundario);
  font-size: 13px;
  cursor: pointer;
}

.chamados-abas button:hover,
.chamados-abas button[aria-pressed='true'] {
  color: var(--chamados-azul);
}

.chamados-abas button[aria-pressed='true'] {
  border-bottom-color: var(--cor-primaria, #065dff);
  font-weight: 700;
}

.chamados-filtros {
  display: grid;
  grid-template-columns: minmax(180px, 1fr) minmax(138px, 180px) minmax(138px, 180px) auto;
  align-items: center;
  gap: 9px;
  padding: 11px 15px;
  border-bottom: 1px solid var(--chamados-linha);
  background: var(--chamados-fundo);
  border-radius: 9px 9px 0 0;
}

.chamados-abas + .chamados-filtros {
  border-radius: 0;
}

.chamados-busca {
  position: relative;
  min-width: 0;
}

.chamados-busca svg {
  position: absolute;
  inset-inline-start: 10px;
  top: 50%;
  transform: translateY(-50%);
  pointer-events: none;
  color: var(--chamados-secundario);
}

.chamados-busca input,
.chamados-filtro,
.chamados-por-pagina select {
  width: 100%;
  min-width: 0;
  height: 36px;
  padding: 0 9px;
  border: 1px solid #ccd9e5;
  border-radius: 6px;
  background: white;
  color: var(--chamados-texto);
  font: 13px Arial, sans-serif;
}

.chamados-busca input {
  padding-inline-start: 34px;
}

.chamados-atualizar,
.chamados-navegacao-pagina button {
  display: grid;
  width: 36px;
  height: 36px;
  place-items: center;
  padding: 0;
  border: 1px solid #ccd9e5;
  border-radius: 6px;
  background: white;
  color: var(--chamados-azul);
  cursor: pointer;
}

.chamados-atualizar:hover:not(:disabled),
.chamados-navegacao-pagina button:hover:not(:disabled) {
  background: #eaf2fc;
}

.chamados-atualizar:disabled,
.chamados-navegacao-pagina button:disabled {
  color: #8797a8;
  background: #eef2f6;
  cursor: default;
}

.chamados-painel :deep(.tabela-chamados) {
  margin-top: 0;
}

.chamados-painel :deep(.ag-root-wrapper) {
  border: 0;
  border-radius: 0;
}

.chamados-rodape {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 9px 14px;
  padding: 10px 15px;
  border-top: 1px solid var(--chamados-linha);
  border-radius: 0 0 9px 9px;
  background: var(--chamados-fundo);
  color: var(--chamados-secundario);
  font-size: 13px;
  font-variant-numeric: tabular-nums;
}

.chamados-faixa {
  font-weight: 700;
}

.chamados-controles-pagina,
.chamados-por-pagina,
.chamados-navegacao-pagina {
  display: flex;
  align-items: center;
  gap: 7px;
}

.chamados-controles-pagina {
  flex-wrap: wrap;
  gap: 8px 17px;
}

.chamados-por-pagina select {
  width: auto;
  height: 32px;
}

.chamados-navegacao-pagina button {
  width: 32px;
  height: 32px;
}

.chamados-navegacao-pagina span {
  min-width: 84px;
  text-align: center;
}

.chamados-mensagem {
  margin: 0;
  padding: 15px;
  color: var(--chamados-secundario);
  font-size: 14px;
}

.chamados-erro {
  color: #9f2838;
}

.chamados-sucesso {
  margin-bottom: 12px;
  background: #edf9f0;
  color: #176340;
}

@media (max-width: 900px) {
  .chamados-filtros {
    grid-template-columns: repeat(2, minmax(0, 1fr)) auto;
  }

  .chamados-busca {
    grid-column: 1 / -1;
  }
}

@media (max-width: 480px) {
  .chamados-cabecalho {
    padding: 15px;
  }

  .chamados-filtros,
  .chamados-rodape {
    padding-inline: 10px;
  }

  .chamados-controles-pagina {
    width: 100%;
    justify-content: space-between;
  }
}
</style>
