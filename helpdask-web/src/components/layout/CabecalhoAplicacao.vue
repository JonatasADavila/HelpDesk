<script setup>
import { RouterLink } from 'vue-router'

defineProps({
  nomeUsuario: {
    type: String,
    required: true,
  },
  menuAberto: {
    type: Boolean,
    required: true,
  },
  saindo: {
    type: Boolean,
    default: false,
  },
})

const emitir = defineEmits(['alternar-menu', 'sair'])
</script>

<template>
  <header class="cabecalho">
    <button
      type="button"
      class="alternar-menu"
      :aria-label="menuAberto ? 'Recolher menu' : 'Abrir menu'"
      :aria-expanded="menuAberto"
      aria-controls="menu-lateral"
      @click="emitir('alternar-menu')"
    >
      <span aria-hidden="true">
        {{ menuAberto ? '‹' : '☰' }}
      </span>
    </button>

    <RouterLink :to="{ name: 'chamados'}" class="marca">
      HelpDesk
    </RouterLink>

    <span class="nome-usuario" :title="nomeUsuario">
      {{ nomeUsuario }}
    </span>

    <button
      type="button"
      class="sair"
      :disabled="saindo"
      @click="emitir('sair')"
    >
      {{ saindo ? 'Saindo...' : 'Sair da conta' }}
    </button>
  </header>
</template>

<style scoped>
  .cabecalho {
   display: flex;
   align-items: center;
   flex-wrap: wrap;
   gap: 16px;
   min-height: 76px;
   padding: 16px 24px;
   border-bottom: 1px solid var(--cor-borda);
   background: var(--cor-superficie);
}

.alternar-menu {
  display: grid;
  place-items: center;
  flex-shrink: 0;
  width: 40px;
  height: 40px;
  border: 1px solid var(--cor-borda);
  border-radius: 50%;
  background: #fff;
  color: var(--cor-primaria);
  font-size: 24px;
  cursor: pointer;
}

.marca {
  color: var(--cor-primaria);
  font-size: 22px;
  font-weight: 700;
  text-decoration: none;
}

.nome-usuario {
  overflow: hidden;
  max-width: 35vw;
  margin-left: auto;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.sair {
  padding: 9px 14px;
  border: 1px solid var(--cor-borda);
  border-radius: 6px;
  background: #fff;
  color: var(--cor-menu);
  cursor: pointer;
}

.sair:disabled {
  opacity: 0.5;
  cursor: wait;
}

@media (max-width: 600px) {
  .cabecalho {
    gap: 12px;
    padding: 12px 16px;
  }

  .sair {
    margin-left: auto;
  }

  .nome-usuario {
    order: 4;
    width: 100%;
    max-width: none;
    margin-left: 0;
    font-size: 14px;
  }
}
</style>
