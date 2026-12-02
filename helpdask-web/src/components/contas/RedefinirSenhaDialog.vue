<script setup>
import { onBeforeUnmount, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'

const props = defineProps({
  conta: { type: Object, required: true },
})

const emitir = defineEmits(['fechar', 'salvo'])
const router = useRouter()
const dialogo = ref(null)
const novaSenha = ref('')
const confirmarSenha = ref('')
const enviando = ref(false)
const erro = ref('')
let controle = null

onMounted(() => dialogo.value?.showModal())
onBeforeUnmount(() => controle?.abort())

function fechar() {
  if (!enviando.value) emitir('fechar')
}

async function salvar() {
  if (enviando.value) return

  erro.value = ''

  if (novaSenha.value !== confirmarSenha.value) {
    erro.value = 'As senhas precisam ser iguais.'
    return
  }

  const atual = new AbortController()
  controle = atual
  enviando.value = true

  try {
    const respostaToken = await requisitarApi('/api/seguranca/csrf', {
      cache: 'no-store',
      signal: atual.signal,
    })

    if (!respostaToken.ok) throw new Error('Não foi possível preparar a operação.')

    const { token } = await respostaToken.json()
    if (!token) throw new Error('Token de segurança indisponível.')

    const resposta = await requisitarApi(
      `/api/contas/${encodeURIComponent(props.conta.id)}/redefinir-senha`,
      {
        method: 'POST',
        signal: atual.signal,
        headers: {
          'Content-Type': 'application/json',
          'X-CSRF-TOKEN': token,
        },
        body: JSON.stringify({ novaSenha: novaSenha.value }),
      },
    )

    if (atual.signal.aborted) return

    if (!resposta.ok) {
      const problema = await resposta.json().catch(() => null)
      const detalhes = problema?.erros ?? Object.values(problema?.errors ?? {}).flat()

      erro.value = detalhes.join(' ') ||
        problema?.mensagem ||
        'Não foi possível redefinir a senha.'
      return
    }

    emitir('salvo')
  } catch (falha) {
    if (atual.signal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível confirmar a troca de senha. Tente entrar com a nova senha antes de repetir.'
  } finally {
    if (controle === atual) {
      controle = null
      enviando.value = false
    }
  }
}
</script>

<template>
  <dialog
    ref="dialogo"
    aria-labelledby="titulo-redefinir-senha"
    class="dialogo-senha hd:m-auto hd:rounded-2xl hd:border-0 hd:bg-white hd:p-0 hd:font-sans hd:text-titulo hd:shadow-xl hd:backdrop:bg-slate-950/45"
    @cancel.prevent="fechar"
  >
    <header class="hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:px-6 hd:py-4">
      <h2 id="titulo-redefinir-senha" class="hd:m-0 hd:text-xl hd:font-bold">
        Redefinir senha
      </h2>
      <p class="hd:mb-0 hd:mt-1 hd:text-sm hd:text-slate-600">
        {{ conta.nomeCompleto }}
      </p>
    </header>

    <form class="hd:grid hd:gap-4 hd:p-6" :aria-busy="enviando" @submit.prevent="salvar">
      <label class="hd:block hd:text-sm hd:font-semibold">
        Nova senha
        <input
          v-model="novaSenha"
          class="campo-senha"
          type="password"
          autocomplete="new-password"
          minlength="12"
          maxlength="128"
          required
          autofocus
          :disabled="enviando"
          aria-describedby="requisitos-nova-senha"
        />
      </label>

      <p id="requisitos-nova-senha" class="hd:m-0 hd:text-xs hd:text-slate-600">
        Use ao menos 12 caracteres, com maiúscula, minúscula, número e símbolo.
      </p>

      <label class="hd:block hd:text-sm hd:font-semibold">
        Confirmar senha
        <input
          v-model="confirmarSenha"
          class="campo-senha"
          type="password"
          autocomplete="new-password"
          minlength="12"
          maxlength="128"
          required
          :disabled="enviando"
        />
      </label>

      <p v-if="erro" role="alert" class="hd:m-0 hd:text-sm hd:text-red-700">
        {{ erro }}
      </p>

      <footer class="hd:flex hd:justify-end hd:gap-3 hd:pt-2">
        <button
          type="button"
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-slate-700"
          :disabled="enviando"
          @click="fechar"
        >
          Cancelar
        </button>

        <button
          type="submit"
          class="hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-white hd:disabled:opacity-50"
          :disabled="enviando"
        >
          {{ enviando ? 'Salvando...' : 'Redefinir senha' }}
        </button>
      </footer>
    </form>
  </dialog>
</template>

<style scoped>
.dialogo-senha {
  width: min(440px, calc(100% - 32px));
  max-height: 90dvh;
  overflow-y: auto;
}

.campo-senha {
  display: block;
  box-sizing: border-box;
  width: 100%;
  min-height: 42px;
  margin-top: 6px;
  padding: 9px 12px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  color: inherit;
  font: inherit;
  font-weight: 400;
}
</style>
