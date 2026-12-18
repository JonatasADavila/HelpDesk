<script setup>
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import animacao from '../../assets/loading-animado.svg'

const props = defineProps({
  ativo: { type: Boolean, required: true },
  mensagem: { type: String, default: 'Carregando...' },
})

defineEmits(['fechado'])

const dialogo = ref(null)
const mascara = ref(null)

let saida

function sincronizarLoading() {
  const elemento = dialogo.value
  if (!elemento) return

  if (props.ativo) {
    saida?.cancel()
    saida = undefined
    if (!elemento.open) elemento.showModal()
    return
  }

  if (!elemento.open || !mascara.value || saida) return

  const movimentoReduzido = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  const animacaoSaida = mascara.value.animate(
    [{ opacity: 1 }, { opacity: 0 }],
    { duration: movimentoReduzido ? 160 : 650, easing: 'linear', fill: 'forwards' },
  )
  saida = animacaoSaida

  animacaoSaida.onfinish = () => {
    if (saida !== animacaoSaida) return

    if (!props.ativo) elemento.close()
    animacaoSaida.cancel()
    saida = undefined
  }
}

watch(() => props.ativo, sincronizarLoading, { flush: 'post' })
onMounted(sincronizarLoading)
onBeforeUnmount(() => {
  saida?.cancel()
  dialogo.value?.close()
})
</script>

<template>
  <div :aria-busy="ativo">
    <slot />
  </div>

  <Teleport to="body">
    <dialog
      ref="dialogo"
      class="carregamento-global"
      :aria-label="mensagem"
      closedby="none"
      @cancel.prevent
      @close="$emit('fechado')"
      @keydown.esc.stop.prevent
    >
      <div ref="mascara" class="mascara-loading">
        <div class="conteudo-loading" role="status">
          <img :src="animacao" width="96" height="96" alt="" />
          <span>{{ mensagem }}</span>
        </div>
      </div>
    </dialog>
  </Teleport>
</template>

<style scoped>
.carregamento-global {
  position: fixed;
  inset: 0;
  box-sizing: border-box;
  width: 100%;
  height: 100%;
  max-width: none;
  max-height: none;
  margin: 0;
  padding: 0;
  border: 0;
  background: transparent;
  overflow: hidden;
  overscroll-behavior: contain;
}

.carregamento-global::backdrop {
  background: transparent;
}

.mascara-loading {
  display: grid;
  position: absolute;
  inset: 0;
  place-items: center;
  background: rgb(0 0 0 / 45%);
  color: white;
}

.conteudo-loading {
  display: grid;
  justify-items: center;
  gap: 8px;
  font-size: 16px;
  font-weight: 600;
  text-align: center;
}
</style>
