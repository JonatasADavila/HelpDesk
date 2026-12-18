<script setup>
import {
  computed,
  onBeforeUnmount,
  onMounted,
  ref,
  watch,
} from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import {
  ChevronDown,
  ChevronLeft,
  ChevronRight,
  LogOut,
  Menu,
} from 'lucide-vue-next'
import { resolverVisaoChamados } from '../../services/permissoes'
import { obterIniciais } from '../../utils/iniciais'
import { corAvatar } from '../../utils/corAvatar'

const props = defineProps({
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

const rota = useRoute()
const menuUsuario = ref(null)

const iniciais = computed(() => obterIniciais(props.nomeUsuario))

const estaNosDetalhes = computed(
  () => rota.name === 'chamado-detalhes',
)

const destinoChamados = computed(() => ({
  name: 'chamados',
  query: {
    visao: resolverVisaoChamados(rota.query.visao),
  },
}))

function fecharMenuUsuario(devolverFoco = false) {
  const elemento = menuUsuario.value

  if (!elemento) return

  elemento.open = false

  if (devolverFoco) {
    elemento.querySelector('summary')?.focus()
  }
}

function aoClicarFora(evento) {
  if (!menuUsuario.value?.contains(evento.target)) {
    fecharMenuUsuario()
  }
}

function solicitarSaida() {
  fecharMenuUsuario()
  emitir('sair')
}

watch(
  () => rota.fullPath,
  () => fecharMenuUsuario(),
)

onMounted(() => {
  document.addEventListener('click', aoClicarFora)
})

onBeforeUnmount(() => {
  document.removeEventListener('click', aoClicarFora)
})
</script>

<template>
  <header
    class="hd:flex hd:min-h-[76px] hd:items-center hd:gap-4 hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:bg-white hd:px-5 hd:font-sans"
  >
    <button
      type="button"
      class="hd:flex hd:size-9 hd:shrink-0 hd:items-center hd:justify-center hd:rounded-full hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-0 hd:text-slate-600 hd:transition-colors hd:hover:bg-slate-100"
      :aria-label="menuAberto ? 'Recolher menu' : 'Abrir menu'"
      :aria-expanded="menuAberto"
      aria-controls="menu-lateral"
      @click="emitir('alternar-menu')"
    >
      <ChevronLeft
        v-if="menuAberto"
        :size="20"
        aria-hidden="true"
      />

      <Menu v-else :size="20" aria-hidden="true" />
    </button>

    <nav
      aria-label="Caminho de navegação"
      class="hd:flex hd:min-w-0 hd:flex-1 hd:items-center hd:gap-2 hd:text-sm hd:sm:gap-3 hd:sm:text-base"
    >
      <RouterLink
        :to="destinoChamados"
        class="hd:shrink-0 hd:font-bold hd:text-marca hd:no-underline"
      >
        HelpDesk
      </RouterLink>

      <ChevronRight
        :size="16"
        class="hd:shrink-0 hd:text-slate-400"
        aria-hidden="true"
      />

      <span
        v-if="rota.name === 'contas' || rota.name === 'relatorios'"
        aria-current="page"
        class="hd:truncate hd:font-semibold hd:text-titulo"
      >
        {{ rota.name === 'contas' ? 'Contas' : 'Relatórios' }}
      </span>

      <RouterLink
        v-else-if="rota.name === 'conta-detalhes'"
        :to="{ name: 'contas' }"
        class="hd:truncate hd:font-semibold hd:text-titulo hd:no-underline"
      >
        Contas
      </RouterLink>

      <RouterLink
        v-else
        :to="destinoChamados"
        class="hd:truncate hd:font-semibold hd:text-titulo hd:no-underline"
      >
        Chamados
      </RouterLink>

      <template v-if="estaNosDetalhes || rota.name === 'conta-detalhes'">
        <ChevronRight
          :size="16"
          class="hd:shrink-0 hd:text-slate-400"
          aria-hidden="true"
        />

        <span
          aria-current="page"
          class="hd:truncate hd:text-slate-500"
        >
          Detalhes
        </span>
      </template>
    </nav>

    <details
      ref="menuUsuario"
      class="hd:relative hd:shrink-0"
      @keydown.esc.prevent.stop="fecharMenuUsuario(true)"
    >
      <summary
        class="hd:flex hd:cursor-pointer hd:list-none hd:items-center hd:gap-2 hd:rounded-full hd:p-1"
        :aria-label="'Opções da conta de ' + nomeUsuario"
      >
        <span
          :style="corAvatar(nomeUsuario)"
          class="hd:flex hd:size-10 hd:shrink-0 hd:items-center hd:justify-center hd:rounded-full hd:text-sm hd:font-bold"
          aria-hidden="true"
        >
          {{ iniciais }}
        </span>

        <ChevronDown
          :size="18"
          class="hd:text-slate-600"
          aria-hidden="true"
        />
      </summary>

      <div
        class="hd:absolute hd:right-0 hd:top-full hd:z-30 hd:mt-3 hd:w-64 hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-white hd:p-2 hd:shadow-lg"
      >
        <div class="hd:px-3 hd:py-3">
          <p class="hd:m-0 hd:text-xs hd:text-slate-500">
            Conta conectada
          </p>

          <p
            class="hd:m-0 hd:mt-1 hd:truncate hd:text-sm hd:font-semibold hd:text-titulo"
            :title="nomeUsuario"
          >
            {{ nomeUsuario }}
          </p>
        </div>

        <button
          type="button"
          class="hd:flex hd:w-full hd:items-center hd:gap-3 hd:rounded-lg hd:border-0 hd:bg-white hd:px-3 hd:py-3 hd:text-left hd:text-sm hd:text-red-700 hd:transition-colors hd:hover:bg-red-50 hd:disabled:cursor-wait hd:disabled:opacity-60"
          :disabled="saindo"
          @click="solicitarSaida"
        >
          <LogOut :size="18" aria-hidden="true" />

          {{ saindo ? 'Saindo...' : 'Sair da conta' }}
        </button>
      </div>
    </details>
  </header>
</template>
