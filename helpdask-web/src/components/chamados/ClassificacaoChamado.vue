<script setup>
import { computed, onBeforeUnmount, ref } from 'vue'
import { useRouter } from 'vue-router'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { podeVerTodosOsChamados } from '../../services/permissoes'

const props = defineProps({
  chamado: { type: Object, required: true },
  visao: { type: String, required: true },
  bloqueado: { type: Boolean, default: false },
})

const emitir = defineEmits(['atualizado', 'ocupado'])
const router = useRouter()
const editando = ref(false)
const carregando = ref(false)
const salvando = ref(false)
const erro = ref('')
const categorias = ref([])
const categoriaId = ref(null)
const impacto = ref('')
const urgencia = ref('')
let controle = null

const impactos = { 1: 'Baixo', 2: 'Médio', 3: 'Alto' }
const urgencias = { 1: 'Baixa', 2: 'Média', 3: 'Alta' }

const podeClassificar = computed(() =>
  podeVerTodosOsChamados.value &&
  props.chamado.souResponsavel &&
  props.chamado.situacao !== 5,
)

async function abrir() {
  if (!podeClassificar.value || props.bloqueado) return

  controle?.abort()
  const atual = new AbortController()
  controle = atual

  categoriaId.value = props.chamado.categoriaId ?? null
  impacto.value = props.chamado.impacto ?? ''
  urgencia.value = props.chamado.urgencia ?? ''
  categorias.value = []
  erro.value = ''
  editando.value = true
  carregando.value = true

  try {
    const resposta = await requisitarApi('/api/chamados/categorias', {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (!resposta.ok) throw new Error('Não foi possível carregar as categorias.')

    const dados = await resposta.json()
    if (!atual.signal.aborted) categorias.value = dados
  } catch (falha) {
    if (atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar as categorias. Cancele e tente novamente.'
  } finally {
    if (controle === atual) carregando.value = false
  }
}

function cancelar() {
  if (salvando.value) return

  controle?.abort()
  controle = null
  carregando.value = false
  editando.value = false
  erro.value = ''
}

async function salvar() {
  const atual = controle
  if (!atual || !podeClassificar.value || props.bloqueado || carregando.value || salvando.value) return

  if (!impactos[impacto.value] || !urgencias[urgencia.value]) {
    erro.value = 'Selecione o impacto e a urgência.'
    return
  }

  salvando.value = true
  erro.value = ''
  emitir('ocupado', true)

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (!respostaToken.ok) throw new Error('Não foi possível preparar o envio.')

    const { token } = await respostaToken.json()
    if (!token) throw new Error('Token de segurança indisponível.')

    const id = encodeURIComponent(props.chamado.id)
    const meus = props.visao === 'meus'

    const resposta = await requisitarApi(`/api/chamados/${id}/classificacao?meus=${meus}`, {
      method: 'PUT',
      signal: atual.signal,
      headers: {
        'Content-Type': 'application/json',
        'X-CSRF-TOKEN': token,
      },
      body: JSON.stringify({
        categoriaId: categoriaId.value,
        impacto: impacto.value,
        urgencia: urgencia.value,
      }),
    })

    if (atual.signal.aborted) return

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)
      erro.value = problema?.mensagem ||
        (resposta.status === 403
          ? 'A classificação só pode ser alterada pelo responsável.'
          : 'Não foi possível salvar a classificação.')
      return
    }

    editando.value = false
    emitir('atualizado')
  } catch (falha) {
    if (atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível confirmar a classificação. Confira os dados antes de tentar novamente.'
  } finally {
    salvando.value = false
    emitir('ocupado', false)
  }
}

onBeforeUnmount(() => controle?.abort())
</script>

<template>
  <section class="classificacao-chamado hd:mt-5 hd:border-0 hd:border-t hd:border-solid hd:border-slate-200 hd:pt-4">
    <div class="hd:flex hd:items-center hd:justify-between hd:gap-3">
      <h3 class="hd:m-0 hd:text-base hd:font-bold">Classificação</h3>

      <button
        v-if="podeClassificar && !editando"
        type="button"
        class="botao-classificacao"
        :disabled="bloqueado"
        @click="abrir"
      >
        {{ chamado.impacto && chamado.urgencia ? 'Editar' : 'Classificar' }}
      </button>
    </div>

    <dl v-if="!editando" class="hd:mb-0 hd:mt-3 hd:grid hd:grid-cols-2 hd:gap-3 hd:text-sm">
      <div class="hd:col-span-2">
        <dt class="hd:text-xs hd:font-semibold hd:text-slate-500">Categoria</dt>
        <dd class="hd:m-0">
          <span
            class="etiqueta-nivel"
            :data-nivel="chamado.categoriaNome ? 'categoria' : null"
          >
            {{ chamado.categoriaNome || 'Sem categoria' }}
          </span>
        </dd>
      </div>
      <div>
        <dt class="hd:text-xs hd:font-semibold hd:text-slate-500">Impacto</dt>
        <dd class="hd:m-0 hd:mt-1">
          <span class="etiqueta-nivel" :data-nivel="chamado.impacto">
            {{ impactos[chamado.impacto] ?? 'Não informado' }}
          </span>
        </dd>
      </div>
      <div>
        <dt class="hd:text-xs hd:font-semibold hd:text-slate-500">Urgência</dt>
        <dd class="hd:m-0 hd:mt-1">
          <span class="etiqueta-nivel" :data-nivel="chamado.urgencia">
            {{ urgencias[chamado.urgencia] ?? 'Não informada' }}
          </span>
        </dd>
      </div>
    </dl>

    <form v-else class="hd:mt-3 hd:grid hd:gap-3" @submit.prevent="salvar">
      <label class="hd:text-sm hd:font-semibold">
        Categoria
        <select
          v-model="categoriaId"
          class="campo-classificacao campo-nivel"
          :data-nivel="categoriaId !== null ? 'categoria' : null"
          :disabled="carregando || bloqueado"
        >
          <option :value="null">{{ carregando ? 'Carregando...' : 'Sem categoria' }}</option>
          <option v-for="categoria in categorias" :key="categoria.id" :value="categoria.id">
            {{ categoria.nome }}
          </option>
        </select>
      </label>

      <div class="hd:grid hd:grid-cols-2 hd:gap-3">
        <label class="hd:min-w-0 hd:text-sm hd:font-semibold">
          Impacto
          <select
            v-model="impacto"
            class="campo-classificacao campo-nivel"
            :data-nivel="impacto"
            required
            :disabled="bloqueado"
          >
            <option value="" disabled>Selecione</option>
            <option :value="1">Baixo</option>
            <option :value="2">Médio</option>
            <option :value="3">Alto</option>
          </select>
        </label>

        <label class="hd:min-w-0 hd:text-sm hd:font-semibold">
          Urgência
          <select
            v-model="urgencia"
            class="campo-classificacao campo-nivel"
            :data-nivel="urgencia"
            required
            :disabled="bloqueado"
          >
            <option value="" disabled>Selecione</option>
            <option :value="1">Baixa</option>
            <option :value="2">Média</option>
            <option :value="3">Alta</option>
          </select>
        </label>
      </div>

      <p class="dica-classificacao hd:m-0 hd:text-xs">
        A prioridade é calculada pelo impacto e pela urgência.
      </p>

      <p v-if="erro" role="alert" class="hd:m-0 hd:text-sm hd:text-red-700">
        {{ erro }}
      </p>

      <div class="hd:flex hd:flex-wrap hd:justify-end hd:gap-2">
        <button type="button" class="botao-classificacao" :disabled="bloqueado" @click="cancelar">
          Cancelar
        </button>
        <button type="submit" class="botao-classificacao primaria" :disabled="bloqueado || carregando">
          {{ salvando ? 'Salvando...' : 'Salvar classificação' }}
        </button>
      </div>
    </form>
  </section>
</template>

<style scoped>
.campo-classificacao {
  display: block;
  width: 100%;
  margin-top: 6px;
  padding: 8px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  font: inherit;
}

.botao-classificacao {
  padding: 8px 10px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  color: #334155;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.botao-classificacao.primaria {
  border-color: var(--cor-primaria);
  background: var(--cor-primaria);
  color: white;
}

.botao-classificacao:disabled {
  opacity: 0.55;
  cursor: default;
}

.etiqueta-nivel,
.campo-nivel {
  --fundo-nivel: #f1f5f9;
  --texto-nivel: #475569;
  background-color: var(--fundo-nivel);
  color: var(--texto-nivel);
  font-weight: 600;
}

[data-nivel='1'] {
  --fundo-nivel: #dcfce7;
  --texto-nivel: #166534;
}

[data-nivel='2'] {
  --fundo-nivel: #fef3c7;
  --texto-nivel: #92400e;
}

[data-nivel='3'] {
  --fundo-nivel: #ffedd5;
  --texto-nivel: #9a3412;
}

.etiqueta-nivel {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: 4px 10px;
  font-size: 13px;
}

.campo-nivel {
  box-sizing: border-box;
  min-height: 42px;
  padding: 8px 12px;
  border-color: transparent;
  border-radius: 10px;
  cursor: pointer;
}

.campo-nivel:focus-visible {
  outline: 2px solid var(--cor-primaria);
  outline-offset: 2px;
}

.campo-nivel:disabled {
  cursor: default;
  opacity: 0.65;
}

[data-nivel='categoria'] {
  --fundo-nivel: #e0e7ff;
  --texto-nivel: #3730a3;
}

.classificacao-chamado h3 {
  color: #1e3a8a;
}

.classificacao-chamado dt,
.classificacao-chamado label {
  color: #1e40af;
}

.dica-classificacao {
  color: #475569;
}
</style>
