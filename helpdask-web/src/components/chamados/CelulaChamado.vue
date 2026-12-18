<script setup>
import { computed } from 'vue'
import { RouterLink } from 'vue-router'
import {
  ArrowDown,
  ArrowUp,
  Check,
  ChevronsUp,
  Circle,
  Equal,
  Minus,
  Pause,
  Play,
  X,
} from 'lucide-vue-next'
import { nomeSituacao } from '../../utils/situacaoChamado'
import { obterIniciais } from '../../utils/iniciais'
import { corAvatar } from '../../utils/corAvatar'

const props = defineProps({
  params: {
    type: Object,
    required: true,
  },
})

const chamado = computed(() => props.params.data)
const tipo = computed(() => props.params.colDef.context?.tipo)
const visao = computed(() => props.params.context?.visao ?? 'todos')

const mensagensNaoLidas = computed(() => {
  const quantidade = chamado.value?.mensagensNaoLidas

  return Number.isSafeInteger(quantidade) && quantidade > 0
    ? quantidade
    : 0
})

const descricaoNaoLidas = computed(() =>
  mensagensNaoLidas.value === 1
    ? '1 mensagem não lida'
    : `${mensagensNaoLidas.value} mensagens não lidas`,
 )

const destino = computed(() => ({
  name: 'chamado-detalhes',
  params: { id: chamado.value?.id },
  query: {
    visao: visao.value,
    origemConta: props.params.context?.origemConta,
  },
}))

const situacoes = {
  1: {
    classe: 'hd:bg-indigo-100 hd:text-indigo-800',
    icone: Circle,
  },
  2: {
    classe: 'hd:bg-blue-100 hd:text-blue-700',
    icone: Play,
  },
  3: {
    classe: 'hd:bg-amber-100 hd:text-amber-800',
    icone: Pause,
  },
  4: {
    classe: 'hd:bg-emerald-100 hd:text-emerald-800',
    icone: Check,
  },
  5: {
    classe: 'hd:bg-slate-200 hd:text-slate-700',
    icone: X,
  },
}

const prioridades = {
  1: {
    texto: 'Baixa',
    classe: 'hd:bg-emerald-50 hd:text-emerald-700',
    icone: ArrowDown,
  },
  2: {
    texto: 'Média',
    classe: 'hd:bg-amber-50 hd:text-amber-800',
    icone: Equal,
  },
  3: {
    texto: 'Alta',
    classe: 'hd:bg-orange-50 hd:text-orange-800',
    icone: ArrowUp,
  },
  4: {
    texto: 'Crítica',
    classe: 'hd:bg-rose-50 hd:text-rose-700',
    icone: ChevronsUp,
  },
}

const etiqueta = computed(() => {
  if (tipo.value === 'situacao') {
    return {
      texto: nomeSituacao(chamado.value?.situacao),
      ...(situacoes[chamado.value?.situacao] ?? {
        classe: 'hd:bg-slate-100 hd:text-slate-600',
        icone: Circle,
      }),
    }
  }

  return (
    prioridades[chamado.value?.prioridade] ?? {
      texto: chamado.value?.prioridade == null ? 'A classificar' : 'Não reconhecida',
      classe: 'hd:bg-slate-50 hd:text-slate-500',
      icone: Minus,
    }
  )
})

defineExpose({
  refresh: () => false,
})
</script>

<template>
  <RouterLink
    v-if="tipo === 'chamado' && chamado"
    :to="destino"
    :title="chamado.titulo"
    class="hd:flex hd:h-full hd:w-full hd:min-w-0 hd:flex-col hd:justify-center hd:gap-1 hd:no-underline"
    @click.stop
  >
    <span class="hd:text-xs hd:leading-4 hd:font-semibold hd:text-marca">
      {{ visao === 'meus' ? 'Nº pessoal' : 'Protocolo' }} #{{ chamado.numeroExibicao }}
    </span>

    <span class="hd:flex hd:min-w-0 hd:items-center hd:gap-2">
      <span
        class="hd:min-w-0 hd:truncate hd:text-sm hd:leading-5 hd:font-semibold hd:text-titulo hd:hover:text-marca"
      >
        {{ chamado.titulo || 'Sem título' }}
      </span>

      <span
        v-if="mensagensNaoLidas > 0"
        :title="descricaoNaoLidas"
        :aria-label="descricaoNaoLidas"
        class="hd:inline-flex hd:shrink-0 hd:items-center hd:justify-center hd:rounded-full hd:bg-blue-600 hd:px-2 hd:py-0.5 hd:text-xs hd:font-bold hd:text-white"
      >
        {{ mensagensNaoLidas > 99 ? '99+' : mensagensNaoLidas }}
      </span>
    </span>
  </RouterLink>

  <div
    v-else-if="tipo === 'responsavel'"
    class="hd:flex hd:h-full hd:w-full hd:min-w-0 hd:items-center hd:gap-2 hd:leading-5"
  >
    <span
      v-if="chamado?.possuiResponsavel"
      :style="corAvatar(chamado.responsavelNome)"
      class="hd:flex hd:size-8 hd:shrink-0 hd:items-center hd:justify-center
             hd:rounded-full hd:text-xs hd:font-bold"
      aria-hidden="true"
    >
      {{
        chamado.responsavelNome?.trim()
        ? obterIniciais(chamado.responsavelNome)
        : '?'
      }}
    </span>

    <span v-else class="hd:w-8 hd:shrink-0 hd:text-center hd:text-slate-400" aria-hidden="true">
      -
    </span>

    <span class="hd:min-w-0 hd:truncate hd:text-sm hd:text-slate-700">
      {{ params.value }}
    </span>

    <span v-if="chamado?.souResponsavel" class="hd:shrink-0 hd:text-xs hd:text-marca">
      (você)
    </span>
  </div>

  <span
    v-else-if="tipo === 'situacao' || tipo === 'prioridade'"
    class="hd:inline-flex hd:max-w-full hd:items-center hd:gap-2 hd:rounded-md hd:px-2.5 hd:py-1 hd:text-xs hd:leading-5 hd:font-semibold hd:whitespace-nowrap"
    :class="etiqueta.classe"
  >
    <component :is="etiqueta.icone" :size="15" class="hd:shrink-0" aria-hidden="true" />

    <span class="hd:truncate">{{ etiqueta.texto }}</span>
  </span>
</template>
