<script setup>
  import { computed, ref } from 'vue'
  import { RouterLink, useRoute } from 'vue-router'
  import {
    podeAbrirChamados,
    podeVerTodosOsChamados,
    resolverVisaoChamados,
  } from '../../services/permissoes'

  const emitir = defineEmits(['navegar'])
  const rota = useRoute()
  const grupoAberto = ref(true)

  const mostrarChamados = computed(
    () => podeVerTodosOsChamados.value || podeAbrirChamados.value,
  )

  const destinoChamados = computed(() => ({
    name: 'chamados',
    query: {
        visao: resolverVisaoChamados(rota.query.visao),
    },
  }))

  const estaEmChamados = computed(() =>
    ['chamados', 'chamado-detalhes'].includes(rota.name),
  )
</script>

<template>
  <aside class="menu-lateral">
    <div class="identidade">
      Portal HelpDesk
    </div>

    <nav aria-label="Navegação Principal">
      <div v-if="mostrarChamados" class="grupo">
        <button
          type="button"
          class="botao-grupo"
          :aria-expanded="grupoAberto"
          aria-controls="funcoes-helpdesk"
          @click="grupoAberto = !grupoAberto"
        >
          <span
             class="indicador"
             :class="{ aberto: grupoAberto }"
             aria-hidden="true"
          >
            ▸
          </span>

          <span>HelpDesk</span>
        </button>

        <ul
          id="funcoes-helpdesk"
          v-show="grupoAberto"
          class="submenu"
        >
          <li>
            <RouterLink
              :to="destinoChamados"
              :class="{ selecionado: estaEmChamados }"
              @click="emitir('navegar')"
            >
              Chamados
            </RouterLink>
          </li>
        </ul>
      </div>
    </nav>
  </aside>
</template>

<style scoped>
.menu-lateral {
  background: var(--cor-menu);
  color: #fff;
}

.identidade {
  display: flex;
  align-items: center;
  min-height: 76px;
  padding: 20px 24px;
  border-bottom: 1px solid rgb(255 255 255 / 12%);
  font-size: 18px;
}

nav {
  padding: 20px 12px;
}

.botao-grupo {
  display: flex;
  align-items: center;
  width: 100%;
  padding: 14px 12px;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: inherit;
  text-align: left;
  font-weight: 700;
  cursor: pointer;
  gap: 12px;
}

.botao-grupo:hover {
  background: rgb(255 255 255 / 8%);
}

.indicador {
  display: inline-block;
  transition: transform 150ms;
}

.indicador.aberto {
  transform: rotate(90deg);
}

.submenu {
  margin: 0 0 0 20px;
  padding: 4px 0 4px 14px;
  border-left: 1px solid #8294a4;
  list-style: none;
}

.submenu li {
  position: relative;
}

.submenu li::before {
  position: absolute;
  top: 50%;
  left: -14px;
  width: 12px;
  height: 1px;
  background: #8294a4;
  content: '';
}

.submenu a {
  display: block;
  margin-left: 4px;
  padding: 12px;
  border-radius: 4px;
  color: #dce6ef;
  text-decoration: none;
}

.submenu a:hover,
.submenu a.selecionado {
  background: rgb(255 255 255 / 10%);
  color: #fff;
}

.submenu a.selecionado {
  font-weight: 700;
}
</style>
