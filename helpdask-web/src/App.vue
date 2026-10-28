<script setup>
import { ref } from 'vue'
import { RouterLink, RouterView, useRouter } from 'vue-router'
import {
  usuarioAtual,
  erroSessao,
  encerrarSessao,
} from './services/sessao'

const router = useRouter()
const saindo = ref(false)
const erroSaida = ref('')

async function sair() {
  if (saindo.value) return

  saindo.value = true
  erroSaida.value = ''

  try {
    await encerrarSessao()
    await router.replace({ name: 'login' })
  } catch (falha) {
    erroSaida.value =
      'Não foi possível confirmar a saída. Tente novamente.'
    console.error('Falha ao sair:', falha)
  } finally {
    saindo.value = false
  }
}
</script>

<template>
  <header v-if="usuarioAtual" class="cabecalho">
    <RouterLink :to="{ name: 'chamados' }">
      HelpDesk
    </RouterLink>

    <span>{{ usuarioAtual.nomeCompleto }}</span>

    <button type="button" :disabled="saindo" @click="sair">
      {{ saindo ? 'Saindo...' : 'Sair da conta' }}
    </button>
  </header>

  <p v-if="erroSessao" class="aviso" role="alert">
    {{ erroSessao }}
  </p>

  <p v-if="erroSaida" class="aviso" role="alert">
    {{ erroSaida }}
  </p>

  <RouterView />
</template>

<style scoped>
.cabecalho {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 16px;
  padding: 16px 24px;
  border-bottom: 1px solid #ccc;
  font-family: Arial, sans-serif;
}

.cabecalho button {
  padding: 8px 16px;
  cursor: pointer;
}

.aviso {
  margin: 16px 24px;
  color: #a00000;
}
</style>
