<script setup>
import { computed, ref, watch } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'
import { nomeSituacao } from '../utils/situacaoChamado'
import { formatarData } from '../utils/formatarData'
import { requisitarApi, SessaoExpiradaError} from '../services/api'
import { resolverVisaoChamados} from '../services/permissoes'

const rota = useRoute()
const router = useRouter()

const chamado = ref(null)
const carregando = ref(false)
const erro = ref('')
const naoEncontrado = ref(false)

const visaoAtual = computed(() =>
  resolverVisaoChamados(rota.query.visao),
)

async function carregarChamado(id, visao, sinal) {
  carregando.value = true
  erro.value = ''
  naoEncontrado.value = false
  chamado.value = null

  try {
    const parametros = new URLSearchParams({
      meus: String(visao === 'meus'),
    })

    const endereco =
      '/api/chamados/' +
      encodeURIComponent(id) +
      '?' +
      parametros.toString()

    const resposta = await requisitarApi(endereco, {
      signal: sinal,
      cache: 'no-store',
    })

    if (sinal.aborted) return

    if (resposta.status === 404) {
      naoEncontrado.value = true
      return
    }

    if (!resposta.ok) {
      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (!sinal.aborted) {
      chamado.value = dados
    }
   } catch (falha) {
    if (sinal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar o chamado.'
    console.error('Erro ao consultar chamado:', falha)
  } finally {
    if (!sinal.aborted) {
      carregando.value = false
    }
  }
}

watch(
  [() => rota.params.id, visaoAtual],
  ([id, visao], anterior, aoLimpar) => {
    const controle = new AbortController()

    aoLimpar(() => controle.abort())
    carregarChamado(id, visao, controle.signal)
  },
  { immediate: true },
)
</script>

<template>
  <main class="pagina">
    <RouterLink
      :to="{
        name: 'chamados',
        query: { visao: visaoAtual }
      }"
    >
      Voltar aos chamados
    </RouterLink>

    <h1>Detalhes do chamado</h1>

    <p v-if="carregando" role="status">
      Carregando chamado...
    </p>

    <p v-else-if="erro" role="alert">
      {{ erro }}
    </p>

    <p v-else-if="naoEncontrado">
      Chamado não encontrado.
    </p>

    <article v-else-if="chamado">
      <h2>
        {{ visaoAtual === 'meus' ? 'Chamado nº' : 'Protocolo geral nº' }}
        {{ chamado.numeroExibicao }}
      </h2>

      <h3>Título</h3>
      <p>{{ chamado.titulo }}</p>

      <h3>Descrição</h3>
      <p class="descricao">{{ chamado.descricao }}</p>
      <h3>Situação</h3>
      <p>{{ nomeSituacao(chamado.situacao) }}</p>
      <h3>Data de abertura</h3>
      <p>{{ formatarData(chamado.dataAbertura) }}</p>
    </article>
  </main>
</template>

<style scoped>
.pagina {
  max-width: 1000px;
  margin: 40px auto;
  padding: 24px;
  font-family: Arial, sans-serif;
}

.descricao {
  white-space: pre-wrap;
  overflow-wrap: anywhere;
}
</style>
