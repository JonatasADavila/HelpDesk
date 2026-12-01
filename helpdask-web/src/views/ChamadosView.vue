<script setup>
import { computed, defineAsyncComponent, onBeforeUnmount, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Plus, RefreshCw, Search } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../services/api'
import NovoChamadoDialog from '../components/chamados/NovoChamadoDialog.vue'
import {
  podeAbrirChamados,
  podeVerTodosOsChamados,
  resolverVisaoChamados,
} from '../services/permissoes'
import { acompanharListaChamados } from '../services/acompanharListaChamados'
import { usuarioAtual } from '../services/sessao'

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
const arquivos = ref([])
const enviando = ref(false)
const sucessoEnvio = ref('')
const erroEnvio = ref('')
const formularioAberto = ref(false)
const busca = ref('')
const situacaoSelecionada = ref('')

const chamadosFiltrados = computed(() => {
  const termo = busca.value.trim().toLocaleLowerCase('pt-BR')

  return chamados.value.filter((chamado) => {
    const tituloChamado = String(chamado.titulo ?? '')
      .toLocaleLowerCase('pt-BR')

    const protocolo = String(chamado.numeroExibicao ?? '')

    const correspondeBusca =
      !termo ||
      tituloChamado.includes(termo) ||
      protocolo.includes(termo)

    const correspondeSituacao =
      situacaoSelecionada.value === '' ||
      Number(chamado.situacao) === Number(situacaoSelecionada.value)

    return correspondeBusca && correspondeSituacao
  })
})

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

async function carregarChamados(silenciosa = false) {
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
    const resposta = await requisitarApi(
      `/api/chamados?meus=${somenteMeus.value}`,
      {
        cache: 'no-store',
        signal: controle.signal,
      },
    )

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
      chamados.value = dados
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
  if (enviando.value || !podeAbrirChamados.value) {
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
      throw new Error(
        `Não foi possível preparar o envio: HTTP ${respostaToken.status}`,
      )
    }

    const dadosToken = await respostaToken.json()

    if (!dadosToken.token) {
      throw new Error('O servidor não retornou o token CSRF.')
    }
    const comAnexos = arquivos.value.length > 0
    const headers = { 'X-CSRF-TOKEN': dadosToken.token }
    let body

    if (comAnexos) {
      body = new FormData()
      body.append('titulo', titulo.value)
      body.append('descricao', descricao.value)

      for (const arquivo of arquivos.value) {
        body.append('arquivos', arquivo, arquivo.name)
      }
    } else {
      headers['Content-Type'] = 'application/json'
      body = JSON.stringify({ titulo: titulo.value, descricao: descricao.value })
    }

    const resposta = await requisitarApi(
      comAnexos ? '/api/chamados/com-anexos' : '/api/chamados',
      { method: 'POST', headers, body },
    )

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)

      if (resposta.status === 403) {
        erroEnvio.value =
          'Sua conta não tem permissão para abrir chamados.'
      } else if (resposta.status === 400 && problema?.errors) {
        erroEnvio.value = Object.values(problema.errors).flat().join(' ')
      } else {
        erroEnvio.value =
          'Não foi possível concluir o envio. Confira a lista antes de tentar novamente.'
      }

      return
    }

    const criado = await resposta.json()

    formularioAberto.value = false

    sucessoEnvio.value =
      `Chamado nº ${criado.numeroPessoal} aberto com sucesso!`

    titulo.value = ''
    descricao.value = ''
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

watch(visaoAtual, () => carregarChamados(), { immediate: true})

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
})
</script>

<template>
  <main
    class="hd:w-full hd:px-5 hd:py-7 hd:font-sans hd:sm:px-7 hd:lg:px-8"
  >
    <header
      class="hd:mb-7 hd:flex hd:flex-wrap hd:items-center hd:justify-between hd:gap-4"
    >
      <div>
        <h1
          class="hd:m-0 hd:text-3xl hd:font-bold hd:tracking-tight hd:text-titulo"
        >
          Chamados
        </h1>

        <p class="hd:m-0 hd:mt-2 hd:text-base hd:text-slate-600">
          Organize e acompanhe os atendimentos.
        </p>
      </div>

      <button
        v-if="podeAbrirChamados"
        type="button"
        class="hd:flex hd:items-center hd:gap-2 hd:rounded-lg hd:border-0 hd:bg-marca hd:px-5 hd:py-3 hd:text-base hd:font-semibold hd:text-white hd:hover:bg-blue-700"
        @click="abrirFormulario"
      >
        <Plus :size="22" aria-hidden="true" />
        Novo chamado
      </button>
    </header>

    <nav
      v-if="podeVerTodosOsChamados && podeAbrirChamados"
      aria-label="Visão de chamados"
      class="hd:flex hd:gap-4 hd:border-0 hd:border-b hd:border-solid hd:border-slate-300"
    >
      <button
        type="button"
        :aria-pressed="!somenteMeus"
        class="hd:cursor-pointer hd:border-0 hd:border-b-2 hd:border-solid
               hd:bg-transparent hd:px-3 hd:py-3 hd:text-sm"
        :class="
          !somenteMeus
              ? 'hd:border-marca hd:font-semibold hd:text-marca'
              : 'hd:border-transparent hd:text-slate-600 hd:hover:text-marca'
        "
        @click="selecionarVisao('todos')"
      >
        Todos os chamados
      </button>

      <button
        type="button"
        :aria-pressed="somenteMeus"
        class="hd:cursor-pointer hd:border-0 hd:border-b-2 hd:border-solid
               hd:bg-transparent hd:px-3 hd:py-3 hd:text-sm"
        :class="
          somenteMeus
              ? 'hd:border-marca hd:font-semibold hd:text-marca'
              : 'hd:border-transparent hd:text-slate-600 hd:hover:text-marca'
        "
        @click="selecionarVisao('meus')"
      >
        Meus chamados
      </button>
    </nav>

    <NovoChamadoDialog
      v-if="podeAbrirChamados"
      v-model:titulo="titulo"
      v-model:descricao="descricao"
      v-model:arquivos="arquivos"
      :aberto="formularioAberto"
      :enviando="enviando"
      :erro="erroEnvio"
      @enviar="enviarChamado"
      @fechar="formularioAberto = false"
    />

    <p
      v-if="sucessoEnvio"
      role="status"
      class="hd:my-4 hd:rounded-lg hd:bg-green-50 hd:p-3 hd:text-sm hd:text-green-800"
    >
      {{ sucessoEnvio }}
    </p>

    <h2 id="titulo-lista" class="hd:sr-only">
      {{ tituloLista }}
    </h2>

    <div class="hd:mt-5 hd:flex hd:flex-wrap hd:items-center hd:gap-3">
      <div class="hd:relative hd:w-full hd:sm:max-w-md">
        <label for="busca-chamados" class="hd:sr-only">
          Buscar por título ou protocolo
        </label>

        <Search
          :size="20"
          class="hd:pointer-events-none hd:absolute hd:top-1/2 hd:left-3 hd:-translate-y-1/2 hd:text-slate-500"
          aria-hidden="true"
        />

        <input
          id="busca-chamados"
          v-model="busca"
          type="search"
          placeholder="Buscar por título ou protocolo"
          class="hd:block hd:h-11 hd:w-full hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:pr-3 hd:pl-10 hd:text-sm hd:text-titulo hd:placeholder:text-slate-500"
        />
      </div>

      <div>
        <label for="situacao-chamados" class="hd:sr-only">
          Filtrar por situação
        </label>

        <select
          id="situacao-chamados"
          v-model="situacaoSelecionada"
          class="hd:h-11 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:text-sm hd:text-titulo"
        >
          <option value="">Todas as situações</option>
          <option value="1">Aberto</option>
          <option value="2">Em atendimento</option>
          <option value="3">Aguardando funcionário</option>
          <option value="4">Resolvido</option>
          <option value="5">Fechado</option>
        </select>
      </div>

      <button
        type="button"
        :disabled="carregando"
        aria-label="Atualizar lista"
        title="Atualizar lista"
        class="hd:ml-auto hd:flex hd:size-11 hd:cursor-pointer hd:items-center hd:justify-center hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:p-0 hd:text-slate-600 hd:hover:bg-slate-50 hd:disabled:cursor-wait hd:disabled:opacity-50"
        @click="carregarChamados"
      >
        <RefreshCw
          :size="21"
          :class="{ 'hd:animate-spin': carregando }"
          aria-hidden="true"
        />
      </button>
    </div>

    <p class="hd:mt-3 hd:mb-0 hd:text-xs hd:text-slate-500">
      Busca, filtros e paginação se aplicam aos até 50 chamados recentes carregados.
    </p>

    <p
      v-if="carregando"
      role="status"
      class="hd:py-6 hd:text-slate-600"
    >
      Carregando chamados...
    </p>

    <p
      v-else-if="erro"
      role="alert"
      class="hd:py-6 hd:text-red-700"
    >
      {{ erro }}
    </p>

    <p
      v-else-if="chamadosFiltrados.length === 0"
      role="status"
      class="hd:py-6 hd:text-slate-600"
    >
      {{
        chamados.length === 0
          ? 'Nenhum chamado encontrado.'
          : 'Nenhum chamado corresponde à busca ou à situação selecionada.'
      }}
    </p>

   <TabelaChamados
    v-else
    :key="visaoAtual"
    :chamados="chamadosFiltrados"
    :visao="visaoAtual"
   />
  </main>
</template>

<style scoped>
button {
  cursor: pointer;
}

button:disabled {
  cursor: wait;
}
</style>
