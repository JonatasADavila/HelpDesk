<script setup>
import { onBeforeUnmount, computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { requisitarApi, SessaoExpiradaError } from '../services/api'
import TabelaContas from '../components/contas/TabelaContas.vue'
import ContaDetalhes from '../components/contas/ContaDetalhes.vue'
import NovaContaDialog from '../components/contas/NovaContaDialog.vue'
import { perfisPodemAbrirChamados, podeAdministrarContas } from '../services/permissoes'
import RedefinirSenhaDialog from '../components/contas/RedefinirSenhaDialog.vue'
import ConfirmarStatusContaDialog from '../components/contas/ConfirmarStatusContaDialog.vue'

const props = defineProps({ id: String })
const versaoConta = ref(0)
const router = useRouter()
const contas = ref([])
const contasQuePodemAbrirChamados = computed(() =>
  contas.value.filter(conta => conta.ativa && perfisPodemAbrirChamados(conta.perfis ?? [])),
)
const carregando = ref(true)
const erro = ref('')

let controle = null
const cadastroAberto = ref(false)
const contaEmEdicao = ref(null)
const statusPendente = ref(null)

const contaNoFormulario = computed(() => {
  const conta = contaEmEdicao.value
  if (!conta) return null

  return {
    ...conta,
    ativa: statusPendente.value ?? conta.ativa,
  }
})
const contaParaRedefinir = ref(null)
const contaParaConfirmarStatus = ref(null)
const setores = ref([])
const carregandoSetores = ref(false)
const enviando = ref(false)
const erroCadastro = ref('')
const sucessoCadastro = ref('')
let controleCadastro = null

async function carregarContas() {
  controle?.abort()
  const atual = new AbortController()
  controle = atual
  carregando.value = true
  erro.value = ''

  try {
    const resposta = await requisitarApi('/api/contas', {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (resposta.status === 403) {
      await router.replace({ name: 'chamados' })
      return
    }

    if (!resposta.ok) throw new Error(`HTTP ${resposta.status}`)

    const dados = await resposta.json()
    if (!atual.signal.aborted) contas.value = dados
  } catch (falha) {
    if (atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar as contas.'
  } finally {
    if (controle === atual && !atual.signal.aborted) {
      carregando.value = false
    }
  }
}

async function abrirCadastro(conta = null) {
  if (cadastroAberto.value) return

  const atual = new AbortController()
  controleCadastro = atual
  contaEmEdicao.value = conta
  cadastroAberto.value = true
  carregandoSetores.value = true
  setores.value = []
  sucessoCadastro.value = ''

  try {
    const resposta = await requisitarApi('/api/contas/setores', {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (!resposta.ok) throw new Error(`HTTP ${resposta.status}`)

    const dados = await resposta.json()
    if (!atual.signal.aborted) setores.value = dados
  } catch (falha) {
    if (atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erroCadastro.value = 'Não foi possível carregar os setores. Você pode criar a conta sem setor.'
  } finally {
    if (controleCadastro === atual) carregandoSetores.value = false
  }
}

function fecharCadastro() {
  controleCadastro?.abort()
  controleCadastro = null
  cadastroAberto.value = false
  contaEmEdicao.value = null
  statusPendente.value = null
}

async function salvarConta(dados) {
  const atual = controleCadastro
  if (!atual || enviando.value) return

  const id = contaEmEdicao.value?.id
  const endereco = id ? `/api/contas/${encodeURIComponent(id)}` : '/api/contas'

  const dadosEnvio = id && statusPendente.value !== null
    ? { ...dados, ativa: statusPendente.value }
    : dados

  enviando.value = true
  erroCadastro.value = ''

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (!respostaToken.ok) throw new Error('Não foi possível preparar o cadastro.')

    const { token } = await respostaToken.json()
    if (!token) throw new Error('Token de segurança indisponível.')

    const resposta = await requisitarApi(endereco, {
      method: id ? 'PUT' : 'POST',
      signal: atual.signal,
      headers: {
        'Content-Type': 'application/json',
        'X-CSRF-TOKEN': token,
      },
      body: JSON.stringify(dadosEnvio),
    })

    if (atual.signal.aborted) return

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)
      const detalhes = problema?.erros ?? Object.values(problema?.errors ?? {}).flat()

      erroCadastro.value = detalhes.join(' ') ||
        problema?.mensagem ||
        'Não foi possível criar a conta.'
      return
    }

    fecharCadastro()
    sucessoCadastro.value = id
      ? 'Conta atualizada com sucesso.'
      : 'Conta criada com sucesso.'

    if (props.id) versaoConta.value++
    else await carregarContas()
  } catch (falha) {
    if (atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erroCadastro.value = 'Não foi possível confirmar o cadastro. Confira a lista antes de tentar novamente.'
  } finally {
    enviando.value = false
  }
}

function pedirConfirmacaoStatus(conta) {
  if (!podeAdministrarContas.value || enviando.value) return

  contaParaConfirmarStatus.value = conta
}

function confirmarStatusNoFormulario(conta) {
  const original = contaEmEdicao.value
  if (!original || original.id !== conta.id) return

  const novoStatus = !conta.ativa
  statusPendente.value = novoStatus === original.ativa ? null : novoStatus
  contaParaConfirmarStatus.value = null
}

function abrirRedefinicao(conta) {
  if (!podeAdministrarContas.value || enviando.value) return

  sucessoCadastro.value = ''
  contaParaRedefinir.value = conta
}

function concluirRedefinicao() {
  contaParaRedefinir.value = null
  sucessoCadastro.value = 'Senha redefinida com sucesso.'
}

watch(() => props.id, () => {
  fecharCadastro()
  contaParaConfirmarStatus.value = null
  contaParaRedefinir.value = null
  sucessoCadastro.value = ''
  controle?.abort()
  if (!props.id) void carregarContas()
}, { immediate: true })
onBeforeUnmount(() => {
  controle?.abort()
  controleCadastro?.abort()
})
</script>

<template>
  <main class="hd:w-full hd:px-5 hd:py-7 hd:font-sans hd:sm:px-7 hd:lg:px-10">
    <header v-if="!id" class="contas-cabecalho">
      <h1>Contas</h1>

      <button
        v-if="podeAdministrarContas"
        type="button"
        class="contas-nova"
        @click="abrirCadastro()"
      >
        Nova conta
      </button>
    </header>

    <p v-if="sucessoCadastro" role="status" class="hd:mt-4 hd:text-sm hd:text-green-700">
      {{ sucessoCadastro }}
    </p>

    <NovaContaDialog
      v-if="podeAdministrarContas && cadastroAberto"
      :conta="contaNoFormulario"
      :setores="setores"
      :status-pendente="statusPendente !== null"
      :carregando-setores="carregandoSetores"
      :enviando="enviando"
      :erro="erroCadastro"
      @fechar="fecharCadastro"
      @enviar="salvarConta"
      @alterar-status="pedirConfirmacaoStatus"
      @redefinir-senha="abrirRedefinicao"
    />

    <ConfirmarStatusContaDialog
      v-if="podeAdministrarContas && contaParaConfirmarStatus"
      :conta="contaParaConfirmarStatus"
      @fechar="contaParaConfirmarStatus = null"
      @confirmar="confirmarStatusNoFormulario"
    />
    <RedefinirSenhaDialog
      v-if="podeAdministrarContas && contaParaRedefinir"
      :conta="contaParaRedefinir"
      @fechar="contaParaRedefinir = null"
      @salvo="concluirRedefinicao"
    />
    <ContaDetalhes
      v-if="id"
      :id="id"
      :versao="versaoConta"
      @editar="abrirCadastro"
    />

    <p v-else-if="carregando" role="status" class="hd:mt-5 hd:text-slate-600">
      Carregando contas...
    </p>

    <div v-else-if="erro" class="hd:mt-5">
      <p role="alert" class="hd:text-red-700">{{ erro }}</p>
      <button type="button" class="hd:text-marca" @click="carregarContas()">
        Tentar novamente
      </button>
    </div>

    <p v-else-if="contasQuePodemAbrirChamados.length === 0" class="hd:mt-5 hd:text-slate-600">
      Nenhuma conta ativa pode abrir chamados.
    </p>

    <TabelaContas
      v-else
      :contas="contasQuePodemAbrirChamados"
    />
  </main>
</template>

<style scoped>
.contas-cabecalho {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 17px 20px;
  border-radius: 10px;
  background: var(--cor-menu, #203342);
  color: white;
}

.contas-cabecalho h1 {
  margin: 0;
  font-size: clamp(24px, 2.5vw, 31px);
  line-height: 1.1;
  letter-spacing: -0.035em;
}

.contas-nova {
  min-height: 40px;
  padding: 7px 14px;
  border: 0;
  border-radius: 6px;
  background: var(--cor-primaria, #065dff);
  color: white;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
}

.contas-nova:hover {
  background: #1d4ed8;
}
</style>
