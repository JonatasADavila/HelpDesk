<script setup>
import { computed, ref } from 'vue'
import { RouterLink, useRoute } from 'vue-router'
import { ChevronDown, Headset, Ticket, ChartLine, Users } from 'lucide-vue-next'
import {
  podeAbrirChamados,
  podeVerTodosOsChamados,
  resolverVisaoChamados,
  podeConsultarContas,
} from '../../services/permissoes'
import { obterIniciais } from '../../utils/iniciais'
import { corAvatar } from '../../utils/corAvatar'

const props = defineProps({
  nomeUsuario: {
    type: String,
    required: true,
  },
})

const emitir = defineEmits(['navegar'])
const rota = useRoute()
const grupoAberto = ref(true)

const iniciais = computed(() => obterIniciais(props.nomeUsuario))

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
  <aside class="hd:flex hd:h-full hd:flex-col hd:bg-menu-suporte hd:font-sans hd:text-white">
    <RouterLink
      :to="destinoChamados"
      class="hd:flex hd:items-center hd:gap-3 hd:px-6 hd:py-6 hd:text-white hd:no-underline"
      @click="emitir('navegar')"
    >
      <span
        class="hd:flex hd:size-11 hd:shrink-0 hd:items-center hd:justify-center
               hd:rounded-xl hd:bg-marca hd:text-3xl hd:font-bold hd:text-white"
        aria-hidden="true"
      >
        H
      </span>

      <span>
        <span class="hd:block hd:text-2xl hd:font-bold hd:leading-tight">
          HelpDesk
        </span>

        <span class="hd:block hd:mt-1 hd:text-sm hd:text-slate-300">
          Portal de suporte
        </span>
      </span>
    </RouterLink>

    <nav
      aria-label="Navegação principal"
      class="hd:flex-1 hd:px-3 hd:py-5"
    >
      <div v-if="mostrarChamados">
        <button
          type="button"
          class="hd:flex hd:w-full hd:cursor-pointer hd:items-center hd:gap-3
                 hd:rounded-lg hd:border-0 hd:bg-transparent hd:px-4 hd:py-3
                 hd:text-left hd:text-sm hd:font-semibold hd:text-slate-200
                 hd:transition-colors hd:hover:bg-white/5"
          :aria-expanded="grupoAberto"
          aria-controls="funcoes-helpdesk"
          @click="grupoAberto = !grupoAberto"
        >
          <Headset :size="20" aria-hidden="true" />

          <span class="hd:flex-1">HelpDesk</span>

          <ChevronDown
            :size="16"
            class="hd:transition-transform"
            :class="{ 'hd:-rotate-90': !grupoAberto }"
            aria-hidden="true"
          />
        </button>

        <ul
          id="funcoes-helpdesk"
          v-show="grupoAberto"
          role="list"
          class="hd:m-0 hd:mt-2 hd:list-none hd:space-y-1 hd:p-0 hd:pl-4"
        >
          <li>
            <RouterLink
              :to="destinoChamados"
              class="hd:relative hd:flex hd:items-center hd:gap-3 hd:rounded-xl
                     hd:px-4 hd:py-3 hd:text-sm hd:no-underline hd:transition-colors"
              :class="
                estaEmChamados
                  ? 'hd:bg-white/15 hd:text-white'
                  : 'hd:text-slate-300 hd:hover:bg-white/5 hd:hover:text-white'
              "
              @click="emitir('navegar')"
            >
              <span
                v-if="estaEmChamados"
                class="hd:absolute hd:inset-y-2 hd:left-0 hd:w-1 hd:rounded-full hd:bg-marca"
                aria-hidden="true"
              />

              <Ticket :size="21" aria-hidden="true" />

              <span class="hd:font-semibold">Chamados</span>
            </RouterLink>
          </li>
          <li v-if="podeConsultarContas">
            <RouterLink
              :to="{ name: 'contas' }"
              class="hd:relative hd:flex hd:items-center hd:gap-3 hd:rounded-xl
                     hd:px-4 hd:py-3 hd:text-sm hd:no-underline hd:transition-colors"
              :class="rota.name === 'contas'
                ? 'hd:bg-white/15 hd:text-white'
                : 'hd:text-slate-300 hd:hover:bg-white/5 hd:hover:text-white'"
              @click="emitir('navegar')"
            >
              <span
                v-if="rota.name === 'contas'"
                class="hd:absolute hd:inset-y-2 hd:left-0 hd:w-1 hd:rounded-full hd:bg-marca"
                aria-hidden="true"
              />

              <Users :size="21" aria-hidden="true" />
              <span class="hd:font-semibold">Contas</span>
            </RouterLink>
          </li>

          <li v-if="podeVerTodosOsChamados">
            <RouterLink
              :to="{ name: 'relatorios' }"
              class="hd:relative hd:flex hd:items-center hd:gap-3 hd:rounded-xl hd:px-4 hd:py-3 hd:text-sm hd:no-underline"
              :class="rota.name === 'relatorios'
                ? 'hd:bg-white/15 hd:text-white'
                : 'hd:text-slate-300 hd:hover:bg-white/5 hd:hover:text-white'"
              @click="emitir('navegar')"
            >
              <span
                v-if="rota.name === 'relatorios'"
                class="hd:absolute hd:inset-y-2 hd:left-0 hd:w-1 hd:rounded-full hd:bg-marca"
                aria-hidden="true"
              />
              <ChartLine :size="21" aria-hidden="true" />
              <span class="hd:font-semibold">Relatórios</span>
            </RouterLink>
          </li>
        </ul>
      </div>
    </nav>

    <div class="hd:flex hd:items-center hd:gap-3 hd:border-0 hd:border-t
                hd:border-solid hd:border-white/15 hd:px-5 hd:py-5">
      <span
        :style="corAvatar(nomeUsuario)"
        class="hd:flex hd:size-10 hd:shrink-0 hd:items-center hd:justify-center hd:rounded-full hd:text-sm hd:font-bold"
        aria-hidden="true"
      >
        {{ iniciais }}
      </span>

      <span
        class="hd:min-w-0 hd:flex-1 hd:truncate hd:text-sm hd:font-semibold hd:text-white"
        :title="nomeUsuario"
      >
        {{ nomeUsuario }}
      </span>
    </div>
  </aside>
</template>
