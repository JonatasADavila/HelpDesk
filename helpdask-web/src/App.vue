<script setup>
import { ref } from 'vue'
import { RouterView, useRouter } from 'vue-router'
import MenuLateral from './components/layout/MenuLateral.vue'
import CabecalhoAplicacao from './components/layout/CabecalhoAplicacao.vue'
import {
  usuarioAtual,
  erroSessao,
  encerrarSessao,
} from './services/sessao'

const router = useRouter()
const menuAberto = ref(true)
const saindo = ref(false)
const erroSaida = ref('')

function fecharMenuEmTelaPequena() {
  if (window.matchMedia('(max-width: 900px)').matches) {
    menuAberto.value = false
  }
}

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
  <div
    v-if="usuarioAtual"
    class="estrutura"
    :class="{ 'menu-fechado': !menuAberto }"
  >
    <CabecalhoAplicacao
      class="area-cabecalho"
      :nome-usuario="usuarioAtual.nomeCompleto"
      :menu-aberto="menuAberto"
      :saindo="saindo"
      @alternar-menu="menuAberto = !menuAberto"
      @sair="sair"
    />

    <MenuLateral
      id="menu-lateral"
      v-show="menuAberto"
      class="area-menu"
      :nome-usuario="usuarioAtual.nomeCompleto"
      @navegar="fecharMenuEmTelaPequena"
    />

    <div class="area-conteudo">
      <p v-if="erroSessao" class="aviso" role="alert">
        {{ erroSessao }}
      </p>

      <p v-if="erroSaida" class="aviso" role="alert">
        {{ erroSaida }}
      </p>

      <RouterView />
    </div>
  </div>

  <div v-else class="tela-acesso">
    <p v-if="erroSessao" class="aviso" role="alert">
      {{ erroSessao }}
    </p>

    <p v-if="erroSaida" class="aviso" role="alert">
      {{ erroSaida }}
    </p>

    <RouterView />
  </div>
</template>

<style scoped>
.estrutura {
  display: grid;
  grid-template-columns: 270px minmax(0, 1fr);
  grid-template-rows: auto 1fr;
  grid-template-areas:
    'menu cabecalho'
    'menu conteudo';
  min-height: 100dvh;
  background: var(--cor-fundo);
}

.estrutura.menu-fechado {
  grid-template-columns: minmax(0, 1fr);
  grid-template-areas:
    'cabecalho'
    'conteudo';
}

.area-cabecalho {
  grid-area: cabecalho;
  position: sticky;
  top: 0;
  z-index: 10;
}

.area-menu {
  grid-area: menu;
  position: sticky;
  top: 0;
  height: 100dvh;
  overflow-y: auto;
}

.area-conteudo {
  grid-area: conteudo;
  min-width: 0;
}

.tela-acesso {
  min-height: 100dvh;
  padding: 16px;
}

.aviso {
  margin: 16px 24px;
  color: #a00000;
}

@media (max-width: 900px) {
  .estrutura {
    grid-template-columns: minmax(0, 1fr);
    grid-template-rows: auto auto 1fr;
    grid-template-areas:
      'cabecalho'
      'menu'
      'conteudo';
  }

  .estrutura.menu-fechado {
    grid-template-rows: auto 1fr;
    grid-template-areas:
      'cabecalho'
      'conteudo';
  }

  .area-menu {
    position: static;
    height: auto;
  }
}
</style>
