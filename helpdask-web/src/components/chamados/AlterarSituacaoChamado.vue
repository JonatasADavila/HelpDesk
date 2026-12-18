<script setup>
import { computed, onBeforeUnmount, ref, useId, watch } from 'vue'
import { useRouter } from 'vue-router'
import { Check, ChevronDown, LoaderCircle } from 'lucide-vue-next'
import { nomeSituacao } from '../../utils/situacaoChamado'
import { podeVerTodosOsChamados } from '../../services/permissoes'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'

const props = defineProps({
  chamado: { type: Object, required: true },
  coresSituacao: { type: Object, required: true },
})

const emitir = defineEmits(['atualizado', 'erro', 'ocupado'])
const router = useRouter()
const idSituacao = useId()
const alterando = ref(false)

const situacaoAtual = computed(() => Number(props.chamado.situacao))
const novaSituacao = ref(situacaoAtual.value)

let ativo = true

const podeAlterar = computed(() =>
  podeVerTodosOsChamados.value &&
  props.chamado.souResponsavel === true &&
  [1, 2, 3, 4].includes(situacaoAtual.value),
)

const opcoes = computed(() =>
  situacaoAtual.value === 4 ? [1, 2, 3, 4, 5] : [1, 2, 3, 4],
)

function situacaoBloqueada(situacao) {
  return props.chamado.prioridade == null && (situacao === 4 || situacao === 5)
}

const corSelecionada = computed(() =>
  props.coresSituacao[novaSituacao.value] ??
  'hd:bg-slate-100 hd:text-slate-700',
)

const corAtual = computed(() =>
  props.coresSituacao[situacaoAtual.value] ??
  'hd:bg-slate-100 hd:text-slate-700',
)

watch(situacaoAtual, (valor) => {
  novaSituacao.value = valor
})

onBeforeUnmount(() => {
  ativo = false
  if (alterando.value) emitir('ocupado', false)
})

async function salvar() {
  if (
    !podeAlterar.value ||
    alterando.value ||
    novaSituacao.value === situacaoAtual.value ||
    !opcoes.value.includes(novaSituacao.value) ||
    situacaoBloqueada(novaSituacao.value)
  ) return

  const id = props.chamado.id
  const dados = {
    situacaoAtual: situacaoAtual.value,
    novaSituacao: novaSituacao.value,
  }

  alterando.value = true
  emitir('ocupado', true)
  emitir('erro', '')

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
    })

    if (!respostaToken.ok) {
      throw new Error('Falha ao preparar a alteração.')
    }

    const dadosToken = await respostaToken.json()

    if (!dadosToken.token) {
      throw new Error('Token CSRF não retornado.')
    }

    if (!ativo) return

    const resposta = await requisitarApi(
      '/api/chamados/' + encodeURIComponent(id) + '/situacao',
      {
        method: 'PATCH',
        headers: {
          'Content-Type': 'application/json',
          'X-CSRF-TOKEN': dadosToken.token,
        },
        body: JSON.stringify(dados),
      },
    )

    if (!ativo) return

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)

      if (!ativo) return

      emitir(
        'erro',
        resposta.status === 403
          ? 'Somente o responsável pode alterar a situação deste chamado.'
          : problema?.mensagem ??
            'Não foi possível alterar a situação. Atualize a página para conferir.',
      )

      if ([403, 404, 409].includes(resposta.status)) {
        emitir('atualizado')
      }

      return
    }

    emitir('atualizado')
  } catch (falha) {
    if (!ativo) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    emitir(
      'erro',
      'Não foi possível confirmar a alteração. Atualize a página antes de tentar novamente.',
    )

    console.error('Erro ao alterar situação:', falha)
  } finally {
    if (ativo) {
      alterando.value = false
      emitir('ocupado', false)
    }
  }
}
</script>

<template>
  <div
    v-if="podeAlterar"
    class="hd:flex hd:flex-wrap hd:items-center hd:gap-2"
  >
    <label :for="idSituacao" class="hd:sr-only">
      Situação do chamado
    </label>

    <div class="hd:relative hd:w-full">
      <select
        :id="idSituacao"
        v-model.number="novaSituacao"
        :disabled="alterando"
        class="hd:block hd:h-11 hd:w-full hd:appearance-none hd:rounded-lg
               hd:border-0 hd:pl-3 hd:pr-8 hd:text-sm hd:font-semibold hd:disabled:opacity-60"
        :class="corSelecionada"
      >
        <option
          v-for="situacao in opcoes"
          :key="situacao"
          :value="situacao"
          :disabled="situacaoBloqueada(situacao)"
        >
          {{ nomeSituacao(situacao) }}{{ situacao === 5 ? ' (definitivo)' : '' }}
        </option>
      </select>

      <ChevronDown
        :size="16"
        class="hd:pointer-events-none hd:absolute hd:top-1/2 hd:right-2
               hd:-translate-y-1/2 hd:text-slate-600"
        aria-hidden="true"
      />
    </div>

    <p v-if="situacaoBloqueada(4)" class="hd:m-0 hd:w-full hd:text-xs hd:font-medium hd:text-amber-800">
      Classifique a prioridade antes de resolver o chamado.
    </p>

    <button
      v-if="novaSituacao !== situacaoAtual" 
      type="button"
      :disabled="alterando"
      class="hd:inline-flex hd:ml-auto hd:h-9 hd:cursor-pointer hd:items-center hd:gap-2 hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:text-sm hd:font-semibold hd:text-white hd:hover:bg-blue-700 hd:disabled:cursor-wait hd:disabled:opacity-60"
      @click="salvar"
    >
      <LoaderCircle
        v-if="alterando"
        :size="17"
        class="hd:animate-spin"
        aria-hidden="true"
      />
      <Check v-else :size="17" aria-hidden="true" />

      {{ alterando ? 'Salvando...' : 'Salvar' }}
    </button>
  </div>

  <span
    v-else
    class="hd:inline-flex hd:items-center hd:gap-2 hd:rounded-lg hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold"
    :class="corAtual"
  >
    <span
      class="hd:size-2 hd:shrink-0 hd:rounded-full hd:bg-current"
      aria-hidden="true"
    ></span>

    {{ nomeSituacao(situacaoAtual) }}
  </span>
</template>
