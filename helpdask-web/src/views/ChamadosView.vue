<script setup>
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { nomeSituacao } from '../utils/situacaoChamado'
import { formatarData } from '../utils/formatarData'
import { requisitarApi, SessaoExpiradaError } from '../services/api'
import {
  podeAbrirChamados,
  podeVerTodosOsChamados,
  resolverVisaoChamados,
} from '../services/permissoes'

const rota = useRoute()
const router = useRouter()

const chamados = ref([])
const carregando = ref(true)
const erro = ref('')
const titulo = ref('')
const descricao = ref('')
const enviando = ref(false)
const sucessoEnvio = ref('')
const erroEnvio = ref('')

const visaoAtual = computed(() =>
  resolverVisaoChamados(rota.query.visao),
)

const somenteMeus = computed(() => visaoAtual.value === 'meus')

const tituloLista = computed(() =>
  somenteMeus.value ? 'Meus chamados' : 'Todos os chamados',
)

let controleConsulta = null

function selecionarVisao(visao) {
  return router.push({
    name: 'chamados',
    query: { visao },
  })
}

async function carregarChamados() {
  controleConsulta?.abort()

  const controle = new AbortController()
  controleConsulta = controle

  carregando.value = true
  erro.value = ''
  chamados.value = []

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
      erro.value = 'Sua conta não tem acesso a esta consulta.'
      return
    }

    if (!resposta.ok) {
      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (!controle.signal.aborted) {
      chamados.value = dados
    }
  } catch (falha) {
    if (controle.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value =
      'Não foi possível carregar os chamados. Tente novamente.'
    console.error('Erro ao consultar chamados:', falha)
  } finally {
    if (!controle.signal.aborted) {
      carregando.value = false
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

    const resposta = await requisitarApi('/api/chamados', {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-CSRF-TOKEN': dadosToken.token,
      },
      body: JSON.stringify({
        titulo: titulo.value,
        descricao: descricao.value,
      }),
    })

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

    sucessoEnvio.value =
      `Chamado nº ${criado.numeroPessoal} aberto com sucesso!`

    titulo.value = ''
    descricao.value = ''

    if (somenteMeus.value) {
      await carregarChamados()
    } else {
      await selecionarVisao('meus')
    }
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

watch(visaoAtual, carregarChamados, { immediate: true })

onBeforeUnmount(() => {
  controleConsulta?.abort()
})
</script>

<template>
  <main class="pagina">
    <h1>HelpDesk</h1>
    <nav
      v-if="podeVerTodosOsChamados && podeAbrirChamados"
      class="abas"
      aria-label="Visão de chamados"
    >
      <button
        type="button"
        :class="{ ativa: !somenteMeus }"
        :aria-pressed="!somenteMeus"
        @click="selecionarVisao('todos')"
      >
        Todos os chamados
      </button>

      <button
        type="button"
        :class="{ ativa: somenteMeus }"
        :aria-pressed="somenteMeus"
        @click="selecionarVisao('meus')"
      >
        Meus chamados
      </button>
    </nav>

    <section
      v-if="podeAbrirChamados"
      aria-labelledby="titulo-formulario"
      >
      <h2 id="titulo-formulario">Abrir Chamado</h2>

      <form @submit.prevent="enviarChamado">
        <div class="campo">
          <label for="titulo">Título do problema</label>
          <input id="titulo"
                 v-model="titulo"
                 type="text"
                 maxlength="100"
                 required />
        </div>

        <div class="campo">
          <label for="descricao">Descrição</label>
          <textarea id="descricao"
                    v-model="descricao"
                    rows="5"
                    maxlength="2000"
                    required></textarea>
        </div>

        <button type="submit" :disabled="enviando">
          {{ enviando ? 'Enviando...' : 'Abrir chamado' }}
        </button>
      </form>
      <p v-if="sucessoEnvio" role="status">
        {{ sucessoEnvio }}
      </p>
      <p v-if="erroEnvio" role="alert">
        {{ erroEnvio }}
      </p>
    </section>
    <h2>{{ tituloLista}}</h2>
    <p>Exibindo até 50 chamados, do maior número para o menor.</p>

    <button type="button"
            :disabled="carregando"
            @click="carregarChamados">
      Atualizar lista
    </button>

    <p v-if="carregando" role="status">Carregando chamados...</p>

    <p v-else-if="erro" role="alert">
      {{ erro }}
    </p>

    <p v-else-if="chamados.length === 0">
      Nenhum chamado encontrado.
    </p>

    <div v-else class="tabela-container">
      <table>
        <caption>
          Chamados registrados
        </caption>

        <thead>
          <tr>
            <th scope="col">
              {{ somenteMeus ? 'Número pessoal' : 'Protocolo geral' }}
            </th>
            <th scope="col">Título</th>
            <th scope="col">Descrição</th>
            <th scope="col">Situacao</th>
            <th scope="col">Abertura</th>

          </tr>
        </thead>

        <tbody>
          <tr v-for="chamado in chamados" :key="chamado.id">
            <td>
              <RouterLink
                 :to="{
                   name: 'chamado-detalhes',
                   params: { id: chamado.id },
                   query: { visao: visaoAtual },
                 }"
                >
                  {{ chamado.numeroExibicao }}
              </RouterLink>
            </td>
            <td>{{ chamado.titulo }}</td>
            <td>{{ chamado.descricao }}</td>
            <td>{{ nomeSituacao(chamado.situacao) }}</td>
            <td>{{ formatarData(chamado.dataAbertura) }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  </main>
</template>

<style scoped>
  .pagina {
    max-width: 1000px;
    margin: 40px auto;
    padding: 24px;
    font-family: Arial, sans-serif;
  }

  button {
    padding: 10px 16px;
    cursor: pointer;
  }

    button:disabled {
      cursor: wait;
    }

  .tabela-container {
    margin-top: 24px;
    overflow-x: auto;
  }

  table {
    width: 100%;
    border-collapse: collapse;
  }

  caption {
    margin-bottom: 12px;
    text-align: left;
  }

  th,
  td {
    padding: 12px;
    border: 1px solid #ccc;
    text-align: left;
    overflow-wrap: anywhere;
  }

  th {
    background-color: #eee;
    color: #222;
  }

  .campo {
    display: flex;
    flex-direction: column;
    gap: 6px;
    margin-bottom: 16px;
  }

  input,
  textarea {
    padding: 10px;
    border: 1px solid #aaa;
    border-radius: 4px;
    font-size: inherit;
  }

  textarea{
    resize: vertical;
  }

  section {
    margin-bottom: 32px;
  }

  .abas {
    display: flex;
    flex-wrap: wrap;
    gap: 8px;
    margin-bottom: 24px;
    border-bottom: 1px solid #ccc;
    padding-bottom: 12px;
  }

  .abas button {
  border: 1px solid #1c5778;
  border-radius: 4px;
  background: #fff;
  color: #1c5778;
  }

  .abas button.ativa {
    background: #1c5778;
    color: #fff;
  }
</style>
