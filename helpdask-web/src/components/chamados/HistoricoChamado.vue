<script setup>
import { ref, useId, watch } from 'vue'
import { useRouter } from 'vue-router'
import { LoaderCircle, RefreshCw } from 'lucide-vue-next'
import { requisitarApi, SessaoExpiradaError } from '../../services/api'
import { formatarData } from '../../utils/formatarData'
import { obterIniciais } from '../../utils/iniciais'
import { nomeSituacao } from '../../utils/situacaoChamado'
import { corAvatar } from '../../utils/corAvatar'

const props = defineProps({
  chamadoId: { type: Number, required: true },
  visao: { type: String, required: true },
  emAba: { type: Boolean, default: false },
})

const router = useRouter()
const tituloId = useId()
const eventos = ref([])
const carregando = ref(false)
const erro = ref('')
const tentativa = ref(0)
const coresSituacao = {
  1: 'hd:bg-indigo-100 hd:text-indigo-800',
  2: 'hd:bg-blue-100 hd:text-blue-700',
  3: 'hd:bg-amber-100 hd:text-amber-800',
  4: 'hd:bg-emerald-100 hd:text-emerald-800',
  5: 'hd:bg-slate-200 hd:text-slate-700',
}

function descreverEvento(evento) {
  switch (Number(evento.tipo)) {
    case 1:
      return 'abriu o chamado.'
    case 2:
      return 'assumiu o chamado.'
    case 3:
      return `alterou a situação de ${nomeSituacao(evento.situacaoAnterior)} para ${nomeSituacao(evento.novaSituacao)}.`
    default:
      return 'registrou uma atualização.'
  }
}

async function carregarHistorico(id, visao, sinal) {
  carregando.value = true
  erro.value = ''
  eventos.value = []

  try {
    const parametros = new URLSearchParams({
      meus: String(visao === 'meus'),
    })

    const resposta = await requisitarApi(
      '/api/chamados/' +
        encodeURIComponent(id) +
        '/historico?' +
        parametros.toString(),
      {
        cache: 'no-store',
        signal: sinal,
      },
    )

    if (sinal.aborted) return

    if (!resposta.ok) {
      throw new Error(`Falha na consulta: HTTP ${resposta.status}`)
    }

    const dados = await resposta.json()

    if (sinal.aborted) return

    if (!Array.isArray(dados)) {
      throw new Error('Resposta de histórico inválida.')
    }

    eventos.value = dados
  } catch (falha) {
    if (sinal.aborted) return

    if (falha instanceof SessaoExpiradaError) {
      await router.replace({ name: 'login' })
      return
    }

    erro.value = 'Não foi possível carregar o histórico deste chamado.'
    console.error('Erro ao consultar histórico:', falha)
  } finally {
    if (!sinal.aborted) {
      carregando.value = false
    }
  }
}

watch(
  [() => props.chamadoId, () => props.visao, tentativa],
  ([id, visao], anterior, aoLimpar) => {
    const controle = new AbortController()

    aoLimpar(() => controle.abort())
    carregarHistorico(id, visao, controle.signal)
  },
  { immediate: true },
)
</script>

<template>
  <section
  :aria-labelledby="tituloId"
  :class="emAba ? [] : [
    'hd:mt-6',
    'hd:border-0',
    'hd:border-t',
    'hd:border-solid',
    'hd:border-slate-200',
    'hd:pt-6',
  ]"
>
    <h2
      :id="tituloId"
      :class="{ 'hd:sr-only': emAba }"
      class="hd:m-0 hd:text-xl hd:font-bold hd:text-titulo"
    >
      Histórico
    </h2>

    <p
      v-if="carregando"
      role="status"
      class="hd:mb-0 hd:mt-4 hd:flex hd:items-center hd:gap-2 hd:text-sm hd:text-slate-500"
    >
      <LoaderCircle
        :size="17"
        class="hd:animate-spin"
        aria-hidden="true"
      />
      Carregando histórico...
    </p>

    <div v-else-if="erro" class="hd:mt-4">
      <p role="alert" class="hd:m-0 hd:text-sm hd:text-red-700">
        {{ erro }}
      </p>

      <button
        type="button"
        class="hd:mt-3 hd:inline-flex hd:cursor-pointer hd:items-center hd:gap-2 hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:text-slate-700 hd:hover:bg-slate-50"
        @click="tentativa++"
      >
        <RefreshCw :size="16" aria-hidden="true" />
        Tentar novamente
      </button>
    </div>

    <p
      v-else-if="eventos.length === 0"
      class="hd:mb-0 hd:mt-4 hd:text-sm hd:text-slate-500"
    >
      Ainda não há eventos registrados para este chamado.
    </p>

    <ol
      v-else
      role="list"
      tabindex="0"
      :aria-labelledby="tituloId"
      class="hd:mb-0 hd:mt-5 hd:max-h-80 hd:list-none hd:space-y-5 hd:overflow-y-auto
             hd:overscroll-contain hd:p-0 hd:pr-3"
    >
      <li
        v-for="evento in eventos"
        :key="evento.id"
        class="hd:flex hd:items-start hd:gap-3"
      >
        <span
          :style="corAvatar(evento.autorNome)"
          class="hd:flex hd:size-9 hd:shrink-0 hd:items-center hd:justify-center
                 hd:rounded-full hd:bg-blue-100 hd:text-xs hd:font-bold hd:text-blue-700"
          aria-hidden="true"
        >
          {{ obterIniciais(evento.autorNome) }}
        </span>

        <div class="hd:min-w-0">
          <p class="texto-evento hd:m-0 hd:text-sm hd:leading-6 hd:text-slate-700">
            <strong class="hd:font-semibold hd:text-titulo">
              {{ evento.autorNome || 'Usuário' }}
            </strong>
            <template v-if="Number(evento.tipo) === 3">
              alterou a situação de
              <span
                :class="coresSituacao[evento.situacaoAnterior]"
                class="hd:inline-block hd:rounded-md hd:px-2 hd:py-0.5
                       hd:align-middle hd:text-xs hd:font-semibold"
              >
                {{ nomeSituacao(evento.situacaoAnterior) }}
              </span>
              para
              <span
                :class="coresSituacao[evento.novaSituacao]"
                class="hd:inline-block hd:rounded-md hd:px-2 hd:py-0.5
                       hd:align-middle hd:text-xs hd:font-semibold"
              >
                {{ nomeSituacao(evento.novaSituacao) }}
              </span>.
            </template>

            <template v-else>
              {{ descreverEvento(evento) }}
            </template>
          </p>

          <time
            :datetime="evento.dataRegistro"
            class="hd:mt-1 hd:block hd:text-xs hd:leading-5 hd:text-slate-500"
          >
            {{ formatarData(evento.dataRegistro) }}
          </time>
        </div>
      </li>
    </ol>
  </section>
</template>
<style scoped>
.texto-evento {
  overflow-wrap: anywhere;
}
</style>
