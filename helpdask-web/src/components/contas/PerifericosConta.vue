<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import {
  ChevronRight, Headphones, Laptop, Monitor, Mouse, Network, Package, Pencil, Plus, Trash2, Usb
} from 'lucide-vue-next'
import { useRouter } from 'vue-router'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { podeConsultarContas } from '../../services/permissoes'
import ConfirmarRemocaoPeriferico from './ConfirmarRemocaoPeriferico.vue'

const props = defineProps({ id: { type: String, required: true } })
const router = useRouter()
const url = computed(() => '/api/contas/' + encodeURIComponent(props.id) + '/perifericos')
const controle = new AbortController()
const lista = ref(null)
const formulario = ref(null)
const remocao = ref(null)
const carregando = ref(false)
const salvando = ref(false)
const erro = ref('')
const dialogo = ref(null)
const selecionadoId = ref(null)
const ficha = ref(null)

const icones = {
  Notebook: Laptop,
  PC: Monitor,
  Mouse,
  Headset: Headphones,
  'Adaptador de rede': Network,
  'Adaptador USB-C': Usb,
}

const camposIdentificacao = [
  { chave: 'modelo', nome: 'Marca e modelo', maximo: 120 },
  { chave: 'identificacao', nome: 'Patrimônio ou nº de série', maximo: 80 },
]
const camposAcesso = [
  { chave: 'nomeComputador', nome: 'Nome do computador', maximo: 80 },
  { chave: 'loginComputador', nome: 'Login do computador', maximo: 80 },
]

const camposHardware = [
  { chave: 'processador', nome: 'Processador', maximo: 120 },
  { chave: 'memoria', nome: 'Memória RAM', maximo: 80, exemplo: 'Ex. 16 GB DDR4' },
  { chave: 'armazenamento', nome: 'Armazenamento', maximo: 120, exemplo: 'Ex. SSD de 512 GB' },
]

const camposSistema = [
  { chave: 'enderecoMac', nome: 'Endereço MAC', maximo: 40 },
  { chave: 'produtoId', nome: 'ID do produto', maximo: 80 },
]

const camposComputador = [...camposAcesso, ...camposHardware, ...camposSistema]

function ehComputador(tipo) {
  return tipo === 'Notebook' || tipo === 'PC'
}

function secoesEquipamento(tipo) {
  if (!ehComputador(tipo)) {
    return [{ nome: 'Identificação', campos: camposIdentificacao }]
  }

  return [
    { nome: 'Identificação', campos: [...camposIdentificacao, ...camposAcesso] },
    { nome: 'Hardware', campos: camposHardware },
    { nome: 'Rede e sistema', campos: camposSistema },
  ]
}

const grupos = computed(() => {
  const itens = lista.value?.equipamentos ?? []
  return [
    { nome: 'Computadores', itens: itens.filter(item => ehComputador(item.tipo)) },
    { nome: 'Acessórios', itens: itens.filter(item => !ehComputador(item.tipo)) },
  ].filter(grupo => grupo.itens.length)
})

const equipamentoAtual = computed(() => {
  const itens = grupos.value.flatMap(grupo => grupo.itens)
  return itens.find(item => item.id === selecionadoId.value) ?? itens[0]
})

const fichaTecnica = computed(() => {
  const item = equipamentoAtual.value
  if (!item) return []

  return secoesEquipamento(item.tipo).map(secao => ({
    nome: secao.nome,
    campos: secao.campos.filter(campo => item.detalhes?.[campo.chave]),
  })).filter(secao => secao.campos.length)
})

async function selecionar(item) {
  selecionadoId.value = item.id

  if (window.matchMedia('(max-width: 720px)').matches) {
    await nextTick()
    ficha.value?.scrollIntoView({ block: 'start' })
  }
}

watch(formulario, (valor) => {
  if (valor && dialogo.value && !dialogo.value.open) dialogo.value.showModal()
}, { flush: 'post' })

function fecharDialogo() {
  if (salvando.value) return
  dialogo.value?.close()
  formulario.value = null
  erro.value = ''
}

async function tratarErro(falha, mensagem) {
  if (controle.signal.aborted) return
  if (falha instanceof SessaoExpiradaError) {
    await router.replace({ name: 'login' })
    return
  }
  erro.value = mensagem
}

async function carregar() {
  carregando.value = true
  erro.value = ''

  try {
    const resposta = await requisitarApi(url.value, { signal: controle.signal })
    if (!resposta.ok) throw new Error()
    lista.value = await resposta.json()
  } catch (falha) {
    await tratarErro(falha, 'Não foi possível carregar os equipamentos.')
  } finally {
    carregando.value = false
  }
}

function abrirFormulario(equipamento) {
  erro.value = ''
  formulario.value = {
    id: equipamento?.id,
    tipo: equipamento?.tipo ?? '',
    descricao: equipamento?.descricao ?? '',
    detalhes: { ...equipamento?.detalhes },
  }
}

function pedirRemocao(equipamento) {
  erro.value = ''
  remocao.value = equipamento
}

function cancelarRemocao() {
  if (salvando.value) return
  remocao.value = null
  erro.value = ''
}

async function obterToken() {
  const resposta = await requisitarApi('/api/seguranca/csrf', { signal: controle.signal })
  if (!resposta.ok) throw new Error()
  const { token } = await resposta.json()
  if (!token) throw new Error()
  return token
}

async function remover() {
  if (!podeConsultarContas.value || salvando.value || !remocao.value) return

  const { id } = remocao.value
  salvando.value = true
  erro.value = ''

  try {
    const token = await obterToken()
    const resposta = await requisitarApi(url.value + '/' + id, {
      method: 'DELETE',
      signal: controle.signal,
      headers: { 'X-CSRF-TOKEN': token },
    })

    if (!resposta.ok && resposta.status !== 404) throw new Error()

    lista.value.equipamentos = lista.value.equipamentos.filter(item => item.id !== id)
    remocao.value = null
  } catch (falha) {
    await tratarErro(falha, 'Não foi possível remover o equipamento.')
  } finally {
    salvando.value = false
  }
}

async function salvar() {
  if (!podeConsultarContas.value || salvando.value || !formulario.value) return

  const { id, tipo, descricao, detalhes } = formulario.value
  salvando.value = true
  erro.value = ''

  try {
    const token = await obterToken()

    const resposta = await requisitarApi(id ? url.value + '/' + id : url.value, {
      method: id ? 'PUT' : 'POST',
      signal: controle.signal,
      headers: { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': token },
      body: JSON.stringify({ tipo, descricao, detalhes }),
    })

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)
      erro.value = problema?.mensagem || 'Não foi possível salvar o equipamento.'
      return
    }

    if (!id) {
      const novoItem = await resposta.json().catch(() => null)
      if (novoItem?.id != null) selecionadoId.value = novoItem.id
    }

    dialogo.value?.close()
    formulario.value = null
    await carregar()
  } catch (falha) {
    await tratarErro(falha, 'Não foi possível salvar o equipamento.')
  } finally {
    salvando.value = false
  }
}

onMounted(carregar)
onBeforeUnmount(() => controle.abort())
</script>

<template>
  <section class="inventario" aria-labelledby="titulo-perifericos" :aria-busy="carregando">
    <header class="inventario-cabecalho">
      <div>
        <h2 id="titulo-perifericos">Periféricos da conta</h2>
        <p v-if="lista">
          {{ lista.equipamentos.length }}
          {{ lista.equipamentos.length === 1 ? 'equipamento cadastrado' : 'equipamentos cadastrados' }}
        </p>
      </div>

      <button v-if="podeConsultarContas && lista" type="button"
        class="inventario-botao inventario-primario" @click="abrirFormulario()">
        <Plus :size="17" aria-hidden="true" />
        Adicionar equipamento
      </button>
    </header>

    <div v-if="erro && !formulario && !remocao" class="inventario-aviso" role="alert">
      {{ erro }}
      <button type="button" class="inventario-botao" @click="carregar">Tentar novamente</button>
    </div>

    <p v-if="carregando" class="inventario-vazio" role="status">Carregando periféricos...</p>
    <p v-else-if="lista && !lista.equipamentos.length" class="inventario-vazio">
      Nenhum equipamento registrado.
    </p>

    <div v-else-if="lista" class="inventario-conteudo">
      <nav class="inventario-lista" aria-label="Equipamentos cadastrados">
        <section v-for="grupo in grupos" :key="grupo.nome" class="equipamentos-grupo">
          <h3>{{ grupo.nome }}</h3>
          <ul>
            <li v-for="item in grupo.itens" :key="item.id">
              <button type="button" class="equipamento-opcao"
                :aria-pressed="equipamentoAtual?.id === item.id"
                aria-controls="ficha-periferico"
                @click="selecionar(item)">
                <component :is="icones[item.tipo] ?? Package" :size="18" aria-hidden="true" />
                <span>
                  <strong>{{ item.tipo }}</strong>
                  <small v-if="item.detalhes?.modelo">{{ item.detalhes.modelo }}</small>
                </span>
                <ChevronRight :size="15" aria-hidden="true" class="equipamento-seta" />
              </button>
            </li>
          </ul>
        </section>
      </nav>

      <article v-if="equipamentoAtual" id="ficha-periferico" ref="ficha"
        class="equipamento-ficha" aria-labelledby="titulo-ficha-periferico">
        <header class="ficha-cabecalho">
          <h3 id="titulo-ficha-periferico">
            <component :is="icones[equipamentoAtual.tipo] ?? Package" :size="19" aria-hidden="true" />
            {{ equipamentoAtual.tipo }}
          </h3>
          <div v-if="podeConsultarContas" class="inventario-acoes">
            <button type="button" class="inventario-botao"
              :aria-label="'Editar ' + equipamentoAtual.tipo" @click="abrirFormulario(equipamentoAtual)">
              <Pencil :size="14" aria-hidden="true" /> Editar
            </button>
            <button type="button" class="inventario-botao inventario-remover"
              :aria-label="'Remover ' + equipamentoAtual.tipo" @click="pedirRemocao(equipamentoAtual)">
              <Trash2 :size="14" aria-hidden="true" /> Remover
            </button>
          </div>
        </header>

        <div v-if="fichaTecnica.length" class="ficha-grupos">
          <section v-for="secao in fichaTecnica" :key="secao.nome" class="ficha-grupo">
            <h4>{{ secao.nome }}</h4>
            <dl>
              <div
                v-for="campo in secao.campos"
                :key="campo.chave"
                :class="{ 'ficha-campo-processador': campo.chave === 'processador' }"
              >
                <dt>{{ campo.nome }}</dt>
                <dd>{{ equipamentoAtual.detalhes[campo.chave] }}</dd>
              </div>
            </dl>
          </section>
        </div>
        <section v-if="equipamentoAtual.descricao" class="ficha-observacoes">
          <h4>Observações</h4>
          <p>{{ equipamentoAtual.descricao }}</p>
        </section>
        <p v-else-if="!fichaTecnica.length" class="inventario-vazio">
          Dados do equipamento ainda não cadastrados.
        </p>
      </article>
    </div>

    <Teleport to="body">
      <dialog
        v-if="formulario"
        ref="dialogo"
        aria-labelledby="titulo-form-equipamento"
        class="dialogo-equipamento"
        @cancel.prevent="fecharDialogo"
      >
        <header class="inventario-cabecalho">
          <h2 id="titulo-form-equipamento">
            {{ formulario.id ? 'Editar equipamento' : 'Adicionar equipamento' }}
          </h2>
        </header>

        <form class="inventario-formulario" @submit.prevent="salvar">
          <div class="inventario-form-corpo">
            <p v-if="erro" role="alert" class="inventario-aviso">{{ erro }}</p>

            <label class="inventario-tipo">
              Tipo
              <select v-model="formulario.tipo" :disabled="salvando" required autofocus>
                <option disabled value="">Selecione o equipamento</option>
                <option v-for="tipo in lista.tipos" :key="tipo">{{ tipo }}</option>
              </select>
            </label>

            <fieldset>
              <legend>Identificação</legend>
              <div class="inventario-form-grade">
                <label v-for="campo in camposIdentificacao" :key="campo.chave">
                  {{ campo.nome }}
                  <input
                    v-model.trim="formulario.detalhes[campo.chave]"
                    :disabled="salvando"
                    :maxlength="campo.maximo"
                  />
                </label>
              </div>
            </fieldset>

            <fieldset v-if="ehComputador(formulario.tipo)">
              <legend>Especificações do computador</legend>
              <div class="inventario-form-grade">
                <label v-for="campo in camposComputador" :key="campo.chave">
                  {{ campo.nome }}
                  <input
                    v-model.trim="formulario.detalhes[campo.chave]"
                    :disabled="salvando"
                    :maxlength="campo.maximo"
                    :placeholder="campo.exemplo"
                  />
                </label>
              </div>
            </fieldset>

            <label>
              Observações
              <textarea
                v-model.trim="formulario.descricao"
                :disabled="salvando"
                :required="formulario.tipo === 'Outro' && !formulario.detalhes.modelo"
                rows="2"
                maxlength="160"
              ></textarea>
            </label>
          </div>

          <footer class="inventario-form-rodape">
            <button type="button" class="inventario-botao" :disabled="salvando" @click="fecharDialogo">
              Cancelar
            </button>
            <button type="submit" class="inventario-botao inventario-primario" :disabled="salvando">
              {{ salvando ? 'Salvando...' : 'Salvar' }}
            </button>
          </footer>
        </form>
      </dialog>
    </Teleport>
 <ConfirmarRemocaoPeriferico v-if="remocao" :equipamento="remocao"
      :removendo="salvando" :erro="erro" @cancelar="cancelarRemocao" @confirmar="remover" />
  </section>
</template>

<style scoped>
.inventario,
.dialogo-equipamento {
  --inventario-linha: #dbe4ef;
  --inventario-fundo: #f5f8fc;
  --inventario-muted: #496073;
  --inventario-texto: #0f172a;
  --inventario-acao: var(--cor-primaria, #065dff);
  min-width: 0;
  color: var(--inventario-texto);
}

.inventario-cabecalho {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 12px;
  padding: 0 0 16px;
  border-bottom: 1px solid var(--inventario-linha);
}

.inventario-cabecalho h2 {
  margin: 0;
  font-size: 21px;
  letter-spacing: -0.02em;
}

.inventario-cabecalho p {
  margin: 4px 0 0;
  color: var(--inventario-muted);
  font-size: 13px;
}

.inventario-botao {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 36px;
  padding: 6px 12px;
  border: 1px solid var(--inventario-linha);
  border-radius: 6px;
  background: white;
  color: var(--inventario-texto);
  font-size: 13px;
  font-weight: 700;
  line-height: 1.3;
  cursor: pointer;
}

.inventario-botao:hover {
  background: var(--inventario-fundo);
}

.inventario-primario {
  border-color: var(--inventario-acao);
  background: var(--inventario-acao);
  color: white;
}

.inventario-primario:hover {
  background: #1d4ed8;
}

.inventario-botao:disabled {
  opacity: 0.65;
  cursor: wait;
}

.inventario-conteudo {
  display: grid;
  grid-template-columns: minmax(215px, 0.86fr) minmax(0, 2.25fr);
  align-items: stretch;
  gap: 16px;
  padding-top: 16px;
}

.inventario-lista,
.equipamento-ficha {
  min-width: 0;
  overflow: hidden;
  border: 1px solid var(--inventario-linha);
  border-radius: 10px;
  background: white;
}

.equipamentos-grupo h3 {
  margin: 0;
  padding: 9px 12px;
  border-bottom: 1px solid var(--inventario-linha);
  background: var(--inventario-fundo);
  color: var(--inventario-muted);
  font-size: 12px;
}

.equipamentos-grupo + .equipamentos-grupo {
  border-top: 1px solid var(--inventario-linha);
}

.equipamentos-grupo ul {
  margin: 0;
  padding: 0;
  list-style: none;
}

.equipamentos-grupo li + li {
  border-top: 1px solid var(--inventario-linha);
}

.equipamento-opcao {
  display: grid;
  width: 100%;
  grid-template-columns: 18px minmax(0, 1fr) 15px;
  align-items: center;
  gap: 9px;
  min-height: 44px;
  padding: 8px 10px;
  border: 0;
  border-inline-start: 3px solid transparent;
  background: white;
  color: var(--inventario-texto);
  text-align: start;
  cursor: pointer;
}

.equipamento-opcao:hover {
  background: var(--inventario-fundo);
}

.equipamento-opcao:focus-visible {
  outline-offset: -4px;
}

.equipamento-opcao[aria-pressed='true'] {
  border-inline-start-color: var(--inventario-acao);
  background: #edf4ff;
  color: #1e40af;
}

.equipamento-opcao strong,
.equipamento-opcao small {
  display: block;
  overflow-wrap: anywhere;
}

.equipamento-opcao strong {
  font-size: 13px;
}

.equipamento-opcao small {
  margin-top: 2px;
  color: var(--inventario-muted);
  font-size: 12px;
}

.equipamento-seta {
  color: var(--inventario-acao);
}

.equipamento-ficha {
  border-color: #bfdbfe;
  scroll-margin-top: 88px;
}

.ficha-cabecalho {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding: 12px 15px;
  border-bottom: 1px solid var(--inventario-linha);
  background: #eff6ff;
}

.ficha-cabecalho h3 {
  display: flex;
  align-items: center;
  gap: 8px;
  margin: 0;
  color: #1e3a8a;
  font-size: 17px;
}

.inventario-acoes {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.inventario-acoes .inventario-botao {
  min-height: 32px;
  padding: 4px 9px;
  color: var(--inventario-acao);
}

.inventario-acoes .inventario-remover {
  color: #a13040;
}

.ficha-grupos {
  display: grid;
  gap: 14px;
  padding: 14px 15px;
  container-type: inline-size;
}

.ficha-grupo {
  min-width: 0;
}

.ficha-grupo h4,
.ficha-observacoes h4 {
  margin: 0;
  color: #1e3a8a;
  font-size: 13px;
}

.ficha-grupo h4 {
  padding-bottom: 6px;
  border-bottom: 1px solid var(--inventario-linha);
}

.ficha-grupo h4 {
  padding-bottom: 6px;
  border-bottom: 1px solid var(--inventario-linha);
}

.ficha-grupo dl {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px 18px;
  margin: 0;
  padding-top: 9px;
}

.ficha-grupo dl > div {
  min-width: 0;
  line-height: 1.35;
}

.ficha-grupo dt {
  color: var(--inventario-muted);
  font-size: 12px;
}

.ficha-grupo dd {
  margin: 3px 0 0;
  overflow-wrap: anywhere;
  font-size: 14px;
  font-weight: 600;
}

.ficha-campo-processador {
  grid-column: 1 / -1;
}

@container (min-width: 680px) {
  .ficha-grupo dl {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }

  .ficha-campo-processador {
    grid-column: span 2;
  }
}

.ficha-grupo dl > :only-child {
  grid-column: 1 / -1;
}

.ficha-observacoes {
  padding: 12px 15px;
  border-top: 1px solid var(--inventario-linha);
  background: var(--inventario-fundo);
}

.ficha-observacoes p {
  margin: 5px 0 0;
  overflow-wrap: anywhere;
  white-space: pre-wrap;
  font-size: 13px;
}

.inventario-vazio,
.inventario-aviso {
  margin: 0;
  padding: 14px 13px;
  color: var(--inventario-muted);
  font-size: 13px;
  line-height: 1.4;
}

.inventario-aviso {
  color: #a13040;
}

.dialogo-equipamento {
  width: min(660px, calc(100% - 28px));
  max-height: calc(100dvh - 28px);
  margin: auto;
  padding: 0;
  overflow-y: auto;
  border: 1px solid var(--inventario-linha);
  border-radius: 9px;
  background: white;
}

.dialogo-equipamento::backdrop {
  background: rgb(15 23 42 / 40%);
}

.dialogo-equipamento .inventario-cabecalho,
.inventario-form-corpo,
.inventario-form-rodape {
  padding: 15px 18px;
}

.inventario-form-corpo {
  display: grid;
  gap: 15px;
}

.inventario-form-corpo fieldset {
  min-width: 0;
  margin: 0;
  padding: 8px 0 0;
  border: 0;
  border-top: 1px solid var(--inventario-linha);
}

.inventario-form-corpo legend {
  padding: 0 8px 0 0;
  font-size: 13px;
  font-weight: 700;
}

.inventario-form-grade {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 9px 12px;
}

.inventario-form-corpo label {
  display: grid;
  min-width: 0;
  gap: 4px;
  color: var(--inventario-muted);
  font-size: 13px;
  font-weight: 600;
}

.inventario-tipo {
  max-width: 260px;
}

.inventario-form-corpo :is(input, select, textarea) {
  width: 100%;
  min-height: 35px;
  padding: 6px 8px;
  border: 1px solid #cbd8e3;
  border-radius: 5px;
  background: white;
  color: var(--inventario-texto);
  font: 400 14px Arial, sans-serif;
}

.inventario-form-corpo textarea {
  resize: vertical;
}

.inventario-form-rodape {
  position: sticky;
  bottom: 0;
  display: flex;
  justify-content: flex-end;
  flex-wrap: wrap;
  gap: 8px;
  border-top: 1px solid var(--inventario-linha);
  background: var(--inventario-fundo);
}

.inventario > .inventario-cabecalho {
  padding-bottom: 18px;
}

.inventario > .inventario-cabecalho h2 {
  font-size: 23px;
}

.inventario-conteudo {
  gap: 20px;
  padding-top: 19px;
}

.equipamentos-grupo h3 {
  padding: 10px 14px;
}

.equipamento-opcao {
  min-height: 52px;
  padding: 10px 12px;
}

.equipamento-opcao strong {
  font-size: 14px;
}

.ficha-cabecalho {
  padding: 15px 18px;
}

.ficha-cabecalho h3 {
  font-size: 18px;
}

.ficha-grupos {
  gap: 16px;
  padding: 17px 18px;
}

@media (max-width: 720px) {
  .inventario-conteudo {
    grid-template-columns: 1fr;
    gap: 12px;
  }
}

@media (max-width: 430px) {
  .inventario-form-grade {
    grid-template-columns: 1fr;
  }
}

.dialogo-equipamento {
  border-color: #bfdbfe;
  background: linear-gradient(180deg, #eff6ff 0, #fff 110px);
  box-shadow: 0 2px 8px rgb(30 58 138 / 10%);
}

.dialogo-equipamento .inventario-cabecalho {
  border-bottom-color: #dbeafe;
}

.dialogo-equipamento .inventario-cabecalho h2,
.dialogo-equipamento .inventario-form-corpo legend {
  color: #1e3a8a;
}

.dialogo-equipamento .inventario-form-corpo label {
  color: #1e40af;
}

.dialogo-equipamento .inventario-form-corpo fieldset {
  border-top-color: #93c5fd;
}

.dialogo-equipamento .inventario-form-corpo :is(input, select, textarea) {
  border-color: #bfdbfe;
}

.dialogo-equipamento .inventario-tipo select {
  background: #eff6ff;
  color: #1e3a8a;
}

.dialogo-equipamento .inventario-form-corpo :is(input, select, textarea):focus-visible {
  outline: 2px solid #2563eb;
  outline-offset: 2px;
}

.dialogo-equipamento .inventario-form-rodape {
  border-top-color: #dbeafe;
  background: #f8fbff;
}
</style>
