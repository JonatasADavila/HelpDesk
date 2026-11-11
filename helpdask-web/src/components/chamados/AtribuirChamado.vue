<script setup>
import { computed, onBeforeUnmount, ref } from 'vue'
import { useRouter } from 'vue-router'
import { LoaderCircle, UserRound } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { podeVerTodosOsChamados } from '../../services/permissoes'

const props = defineProps({
  chamado: {
    type: Object,
    required: true,
  },
})

const emitir = defineEmits(['atualizado', 'erro', 'ocupado'])
const router = useRouter()
const atribuindo = ref(false)

let ativo = true

const podeAssumir = computed(
  () =>
    podeVerTodosOsChamados.value &&
    !props.chamado.possuiResponsavel &&
    [1, 2, 3, 4].includes(Number(props.chamado.situacao)),
)

onBeforeUnmount(() => {
  ativo = false
  if (atribuindo.value) emitir('ocupado', false)
})

async function atribuir() {
  if (!podeAssumir.value || atribuindo.value) return

  const id = props.chamado.id

  atribuindo.value = true
  emitir('ocupado', true)
  emitir('erro', '')

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
    })

    if (!respostaToken.ok) {
      throw new Error('Falha ao preparar a atribuição.')
    }

    const dadosToken = await respostaToken.json()

    if (!dadosToken.token) {
      throw new Error('Token CSRF não retornado.')
    }

    if (!ativo) return

    const resposta = await requisitarApi(
      '/api/chamados/' + encodeURIComponent(id) + '/responsavel',
      {
        method: 'PATCH',
        headers: {
          'X-CSRF-TOKEN': dadosToken.token,
        },
      },
    )

    if (!ativo) return

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)

      if (!ativo) return

      const mensagem =
        resposta.status === 403
          ? 'Sua conta não tem permissão para assumir chamados.'
          : (problema?.mensagem ??
            'Não foi possível atribuir o chamado. Atualize a página para conferir.')

      emitir('erro', mensagem)

      if (resposta.status === 404 || resposta.status === 409) {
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
      'Não foi possível confirmar a atribuição. Atualize a página para conferir quem assumiu o chamado.',
    )

    console.error('Erro ao atribuir chamado:', falha)
  } finally {
    if (ativo) {
      atribuindo.value = false
      emitir('ocupado', false)
    }
  }
}
</script>

<template>
  <button
    v-if="podeAssumir"
    type="button"
    :disabled="atribuindo"
    class="hd:inline-flex hd:cursor-pointer hd:items-center hd:justify-center hd:gap-2 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2.5 hd:text-sm hd:font-semibold hd:text-slate-700 hd:hover:bg-slate-50 hd:disabled:cursor-wait hd:disabled:opacity-60"
    @click="atribuir"
  >
    <LoaderCircle v-if="atribuindo" :size="18" class="hd:animate-spin" aria-hidden="true" />
    <UserRound v-else :size="18" aria-hidden="true" />

    {{ atribuindo ? 'Atribuindo...' : 'Atribuir a mim' }}
  </button>
</template>
