<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'

const router = useRouter()

const email = ref('')
const senha = ref('')
const enviando = ref(false)
const erro = ref('')

async function entrar() {
  if (enviando.value) return

  enviando.value = true
  erro.value = ''

  let etapa = 'preparar o login'

  try {
    const respostaToken = await fetch('/api/seguranca/csrf', {
      credentials: 'same-origin',
      cache: 'no-store',
    })

    if (!respostaToken.ok) {
      throw new Error(
        `Não foi possível preparar o login (HTTP ${respostaToken.status}).`,
      )
    }

    const dadosToken = await respostaToken.json()

    etapa = 'enviar o login'

    const resposta = await fetch('/api/seguranca/login', {
      method: 'POST',
      credentials: 'same-origin',
      headers: {
        'Content-Type': 'application/json',
        'X-CSRF-TOKEN': dadosToken.token,
      },
      body: JSON.stringify({
        email: email.value,
        senha: senha.value,
      }),
    })

    if (resposta.status === 401) {
      erro.value =
        'Não foi possível entrar. Confira suas credenciais ou tente mais tarde.'
      return
    }

    if (!resposta.ok) {
      throw new Error(
        `Não foi possível concluir o login (HTTP ${resposta.status}).`,
      )
    }

    etapa = 'confirmar a sessão'

    const sessao = await fetch('/api/seguranca/sessao', {
      credentials: 'same-origin',
      cache: 'no-store',
    })

    if (sessao.status === 401) {
      throw new Error(
        'As credenciais foram aceitas, mas a sessão não foi reconhecida.',
      )
    }

    if (!sessao.ok) {
      throw new Error(
        `Não foi possível confirmar a sessão (HTTP ${sessao.status}).`,
      )
    }

    etapa = 'abrir a área de chamados'

    await router.replace({ name: 'chamados' })
  } catch (falha) {
    console.error(`Falha ao ${etapa}:`, falha)

    erro.value = falha instanceof Error
      ? falha.message
      : `Não foi possível ${etapa}.`
  } finally {
    senha.value = ''
    enviando.value = false
  }
}
</script>

<template>
  <main class="pagina">
    <h1>Entrar no HelpDesk</h1>

    <form @submit.prevent="entrar">
       <div class="campo">
        <label for="email">E-mail corporativo</label>
        <input
          id="email"
          type="email"
          v-model="email"
          autocomplete="username"
          required
        />
       </div>

       <div class="campo">
        <label for="senha">Senha</label>
        <input
          id="senha"
          type="password"
          v-model="senha"
          autocomplete="current-password"
          required
        />
       </div>

       <button type="submit" :disabled="enviando">
        {{ enviando ? 'Entrando...' : 'Entrar' }}
       </button>
     </form>

     <p v-if="erro" role="alert">{{ erro }}</p>
  </main>
</template>

<style scoped>
.pagina {
  max-width: 420px;
  margin: 20px auto;
  padding: 24px;
  font-family: Arial, sans-serif;
}

.campo {
  display: flex;
  flex-direction: column;
  gap: 6px;
  margin-bottom: 16px;
}

input,
button {
  padding: 10px;
  font: inherit;
}
</style>
