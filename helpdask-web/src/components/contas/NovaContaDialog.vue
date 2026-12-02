<script setup>
import { onMounted, ref } from 'vue'
import { X } from 'lucide-vue-next'

const props = defineProps({
  setores: { type: Array, required: true },
  enviando: { type: Boolean, default: false },
  carregandoSetores: { type: Boolean, default: false },
  erro: { type: String, default: '' },
  conta: { type: Object, default: null },
  statusPendente: { type: Boolean, default: false },
})

const emitir = defineEmits(['fechar', 'enviar', 'alterar-status', 'redefinir-senha'])
const dialogo = ref(null)
const editando = props.conta !== null
const nomeCompleto = ref(props.conta?.nomeCompleto ?? '')
const email = ref(props.conta?.email ?? '')
const senha = ref('')
const perfil = ref('Funcionario')
const setorId = ref(props.conta?.setorId ?? null)

onMounted(() => dialogo.value?.showModal())

function fechar() {
  if (!props.enviando) emitir('fechar')
}

function enviar() {
  if (props.enviando || props.carregandoSetores) return

  const dados = {
    nomeCompleto: nomeCompleto.value.trim(),
    email: email.value.trim(),
    setorId: setorId.value,
  }

  if (!editando) {
    dados.senha = senha.value
    dados.perfil = perfil.value
  }

  emitir('enviar', dados)
}
</script>

<template>
  <dialog
    ref="dialogo"
    aria-labelledby="titulo-nova-conta"
    class="hd:m-auto hd:max-h-[90dvh] hd:w-[calc(100%-2rem)] hd:max-w-lg hd:rounded-2xl hd:border-0 hd:bg-white hd:p-0 hd:font-sans hd:text-titulo hd:shadow-xl hd:backdrop:bg-slate-950/45"
    @cancel.prevent="fechar"
  >
    <header class="hd:flex hd:items-center hd:justify-between hd:gap-4 hd:border-0 hd:border-b hd:border-solid hd:border-slate-200 hd:px-6 hd:py-4">
      <h2 id="titulo-nova-conta" class="hd:m-0 hd:text-xl hd:font-bold">
        {{ editando ? 'Editar conta' : 'Nova conta' }}
      </h2>
      <button
        type="button"
        aria-label="Fechar"
        :disabled="enviando"
        class="hd:flex hd:size-9 hd:items-center hd:justify-center hd:rounded-lg hd:border-0 hd:bg-white hd:text-slate-600 hd:hover:bg-slate-100 hd:disabled:opacity-50"
        @click="fechar"
      >
        <X :size="20" aria-hidden="true" />
      </button>
    </header>

    <form class="hd:grid hd:gap-4 hd:p-6" :aria-busy="enviando" @submit.prevent="enviar">
      <fieldset :disabled="enviando" class="hd:m-0 hd:min-w-0 hd:space-y-4 hd:border-0 hd:p-0">
        <label class="rotulo">
          Nome completo
          <input v-model="nomeCompleto" class="campo" required maxlength="120" autofocus />
        </label>

        <label class="rotulo">
          E-mail
          <input v-model="email" class="campo" type="email" required maxlength="256" />
        </label>

        <template v-if="!editando">
          <label class="rotulo">
            Senha inicial
            <input
              v-model="senha"
              class="campo"
              type="password"
              autocomplete="new-password"
              required
              minlength="12"
              maxlength="128"
              aria-describedby="regra-senha-conta"
            />
          </label>
          <p id="regra-senha-conta" class="hd:text-xs hd:text-slate-600">
            Use ao menos 12 caracteres, com maiúscula, minúscula, número e símbolo.
          </p>
        </template>

        <div :class="{ 'campos-duplos': !editando }">
          <label v-if="!editando" class="rotulo">
            Perfil
            <select v-model="perfil" class="campo">
              <option value="Funcionario">Funcionário</option>
              <option value="AdministradorTI">Administrador de TI</option>
            </select>
          </label>

          <label class="rotulo">
            Setor
            <select v-model="setorId" class="campo" :disabled="carregandoSetores">
              <option :value="null">
                {{ carregandoSetores ? 'Carregando setores...' : 'Sem setor' }}
              </option>
              <option v-for="setor in setores" :key="setor.id" :value="setor.id">
                {{ setor.nome }}
              </option>
            </select>
          </label>
        </div>
      </fieldset>

      <section
        v-if="editando && conta"
        aria-label="Acesso à conta"
        class="hd:rounded-xl hd:border hd:border-solid hd:border-slate-200 hd:bg-slate-50 hd:p-4"
      >
        <div class="hd:flex hd:flex-wrap hd:items-center hd:justify-between hd:gap-2">
          <h3 class="hd:m-0 hd:text-sm hd:font-semibold">Acesso à conta</h3>
          <span
            class="hd:rounded-full hd:px-2.5 hd:py-1 hd:text-xs hd:font-semibold"
            :class="conta.ativa ? 'hd:bg-green-100 hd:text-green-800' : 'hd:bg-slate-200 hd:text-slate-700'"
          >
            {{ conta.ativa ? 'Ativa' : 'Desativada' }}
          </span>
        </div>

        <div class="botoes-acesso">
          <button
            type="button"
            :disabled="enviando"
            class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:font-semibold hd:disabled:opacity-50"
            :class="conta.ativa ? 'hd:text-red-700 hd:hover:bg-red-50' : 'hd:text-green-700 hd:hover:bg-green-50'"
            @click="emitir('alterar-status', conta)"
          >
            {{ conta.ativa ? 'Desativar conta' : 'Ativar conta' }}
          </button>

          <button
            type="button"
            :disabled="enviando"
            class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-3 hd:py-2 hd:text-sm hd:font-semibold hd:text-marca hd:hover:bg-blue-50 hd:disabled:opacity-50"
            @click="emitir('redefinir-senha', conta)"
          >
            Redefinir senha
          </button>
        </div>
        <p v-if="statusPendente" role="status" class="hd:mb-0 hd:mt-3 hd:text-xs hd:text-slate-600">
          A mudança de status será aplicada ao clicar em Salvar alterações.
        </p>
      </section>

      <p v-if="erro" role="alert" class="hd:text-sm hd:text-red-700">{{ erro }}</p>

      <footer class="acoes-conta hd:flex hd:justify-end hd:gap-3">
        <button
          type="button"
          class="hd:rounded-lg hd:border hd:border-solid hd:border-slate-300 hd:bg-white hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-slate-700"
          :disabled="enviando"
          @click="fechar"
        >
          Cancelar
        </button>
        <button
          type="submit"
          class="hd:rounded-lg hd:border-0 hd:bg-marca hd:px-4 hd:py-2 hd:text-sm hd:font-semibold hd:text-white hd:disabled:opacity-50"
          :disabled="enviando || carregandoSetores"
        >
          {{ enviando ? 'Salvando...' : (editando ? 'Salvar alterações' : 'Criar conta') }}
        </button>
      </footer>
    </form>
  </dialog>
</template>

<style scoped>
.rotulo {
  display: block;
  font-size: 14px;
  font-weight: 600;
}

.campo {
  display: block;
  box-sizing: border-box;
  width: 100%;
  min-height: 42px;
  margin-top: 6px;
  padding: 9px 12px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: white;
  color: inherit;
  font: inherit;
  font-weight: 400;
}

.campos-duplos {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.acoes-conta {
  margin-top: 0;
  padding-top: 16px;
  border-top: 1px solid #e2e8f0;
}

.acoes-conta button {
  min-height: 40px;
}

@media (max-width: 480px) {
  .campos-duplos {
    grid-template-columns: 1fr;
  }
}

.botoes-acesso {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  margin-top: 12px;
}

.botoes-acesso button {
  min-height: 40px;
}

@media (max-width: 400px) {
  .botoes-acesso {
    grid-template-columns: 1fr;
  }
}
</style>
