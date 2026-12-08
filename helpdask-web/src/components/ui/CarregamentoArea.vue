<script setup>
import { onBeforeUnmount, onMounted, ref, watch } from 'vue'
import animacao from '../../assets/loading-animado.svg'

const props = defineProps({
  ativo: { type: Boolean, required: true },
  mensagem: { type: String, default: 'Carregando...' },
})

const dialogo = ref(null)

function sincronizarLoading() {
  const elemento = dialogo.value
  if (!elemento) return

  if (props.ativo && !elemento.open) {
    elemento.showModal()
  } else if (!props.ativo && elemento.open) {
    elemento.close()
  }
}

watch(() => props.ativo, sincronizarLoading, { flush: 'post' })
onMounted(sincronizarLoading)
onBeforeUnmount(() => dialogo.value?.close())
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
      @cancel.prevent
    >
      <div class="conteudo-loading" role="status">
        <img :src="animacao" width="96" height="96" alt="" />
        <span>{{ mensagem }}</span>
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
  color: white;
  overflow: hidden;
  overscroll-behavior: contain;
}

.carregamento-global[open] {
  display: grid;
  place-items: center;
}

.carregamento-global::backdrop {
  background: rgb(0 0 0 / 45%);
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
