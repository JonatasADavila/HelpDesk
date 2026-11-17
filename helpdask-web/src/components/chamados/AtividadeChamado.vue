<script setup>
import { nextTick, ref, useId, watch } from 'vue'
import { History, MessageSquare } from 'lucide-vue-next'
import ConversaChamado from './ConversaChamado.vue'
import HistoricoChamado from './HistoricoChamado.vue'

const props = defineProps({
  chamadoId: { type: Number, required: true },
  visao: { type: String, required: true },
})

const id = useId()
const aba = ref('conversa')
const navegacao = ref(null)

const abas = [
  { nome: 'conversa', texto: 'Conversa', icone: MessageSquare },
  { nome: 'historico', texto: 'Histórico', icone: History },
]

async function navegar(evento) {
  if (!['ArrowLeft', 'ArrowRight', 'Home', 'End'].includes(evento.key)) return

  evento.preventDefault()

  const indice = abas.findIndex((item) => item.nome === aba.value)

  const destino =
    evento.key === 'Home'
      ? 0
      : evento.key === 'End'
        ? abas.length - 1
        : (indice + (evento.key === 'ArrowRight' ? 1 : -1) + abas.length) % abas.length

  aba.value = abas[destino].nome

  await nextTick()

  navegacao.value?.querySelectorAll('[role="tab"]')[destino]?.focus()
}

watch(
  () => props.chamadoId,
  () => {
    aba.value = 'conversa'
  },
)
</script>

<template>
  <section :aria-labelledby="id + '-titulo'" class="atividade-chamado">
    <h2 :id="id + '-titulo'" class="titulo-atividade">
      Atividade
    </h2>

    <div
      ref="navegacao"
      role="tablist"
      aria-label="Atividade do chamado"
      class="abas-atividade"
      @keydown="navegar"
    >
      <button
        v-for="item in abas"
        :id="id + '-aba-' + item.nome"
        :key="item.nome"
        type="button"
        role="tab"
        :aria-selected="aba === item.nome"
        :aria-controls="id + '-painel-' + item.nome"
        :tabindex="aba === item.nome ? 0 : -1"
        class="aba-atividade"
        :class="{ ativa: aba === item.nome }"
        @click="aba = item.nome"
      >
        <component :is="item.icone" :size="18" aria-hidden="true" />
        {{ item.texto }}
      </button>
    </div>

    <div
      v-show="aba === 'conversa'"
      :id="id + '-painel-conversa'"
      role="tabpanel"
      :aria-labelledby="id + '-aba-conversa'"
      tabindex="0"
      class="painel-atividade"
    >
      <ConversaChamado
        :chamado-id="chamadoId"
        :visao="visao"
        :ativa="aba === 'conversa'"
        em-aba
      />
    </div>

    <div
      v-show="aba === 'historico'"
      :id="id + '-painel-historico'"
      role="tabpanel"
      :aria-labelledby="id + '-aba-historico'"
      tabindex="0"
      class="painel-atividade"
    >
      <HistoricoChamado
        :chamado-id="chamadoId"
        :visao="visao"
        em-aba
      />
    </div>
  </section>
</template>

<style scoped>
.atividade-chamado {
  margin-top: 24px;
  padding-top: 20px;
  border-top: 1px solid #dbe3ef;
}

.titulo-atividade {
  margin: 0;
  font-size: 20px;
  font-weight: 700;
  color: #1e40af;
}

.abas-atividade {
  display: flex;
  gap: 8px;
  margin-top: 14px;
  border-bottom: 1px solid #dbe3ef;
}

.aba-atividade {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 42px;
  padding: 9px 16px;
  cursor: pointer;
  border: 0;
  border-bottom: 3px solid transparent;
  border-radius: 8px 8px 0 0;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  transition: background-color 0.15s, color 0.15s;
}

.aba-atividade:hover {
  background: #f1f5ff;
  color: #005cff;
}

.aba-atividade.ativa {
  background: #eaf2ff;
  color: #0054e6;
  border-bottom-color: #005cff;
}

.painel-atividade {
  padding-top: 16px;
}
</style>
