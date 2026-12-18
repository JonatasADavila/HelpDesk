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

    <div id="menu-lateral" class="area-menu" :inert="!menuAberto">
      <div class="menu-recorte">
        <MenuLateral
          :nome-usuario="usuarioAtual.nomeCompleto"
          @navegar="fecharMenuEmTelaPequena"
        />
      </div>
    </div>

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
  --largura-menu: 270px;
  --transicao-menu: 460ms cubic-bezier(0.25, 0.1, 0.25, 1);
  display: grid;
  grid-template-columns: var(--largura-menu) minmax(0, 1fr);
  grid-template-rows: auto 1fr;
  grid-template-areas:
    'menu cabecalho'
    'menu conteudo';
  min-height: 100dvh;
  background: var(--cor-fundo);
  transition: grid-template-columns var(--transicao-menu);
}

.estrutura.menu-fechado {
  grid-template-columns: 0px minmax(0, 1fr);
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
  width: var(--largura-menu);
  height: 100dvh;
  overflow-y: auto;
  transform: translateX(0);
  transition: transform var(--transicao-menu);
}

.estrutura.menu-fechado .area-menu {
  transform: translateX(-100%);
}

.menu-recorte {
  height: 100%;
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
  .estrutura,
  .estrutura.menu-fechado {
    grid-template-columns: minmax(0, 1fr);
    grid-template-rows: auto auto 1fr;
    grid-template-areas:
      'cabecalho'
      'menu'
      'conteudo';
  }

  .area-menu {
    display: grid;
    grid-template-rows: 1fr;
    position: static;
    width: auto;
    height: auto;
    overflow: hidden;
    transition: grid-template-rows var(--transicao-menu);
  }

  .estrutura.menu-fechado .area-menu {
    grid-template-rows: 0fr;
    transform: none;
  }

  .menu-recorte {
    min-height: 0;
    height: auto;
    transform: translateX(0);
    transition: transform var(--transicao-menu);
  }

  .estrutura.menu-fechado .menu-recorte {
    transform: translateX(-100%);
  }
}

@media (prefers-reduced-motion: reduce) {
  .estrutura {
    --transicao-menu: 0ms;
  }
}
</style>
