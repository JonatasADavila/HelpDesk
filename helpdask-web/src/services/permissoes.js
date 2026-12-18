import { computed } from 'vue'
import { usuarioAtual } from './sessao'

const perfis = computed(() => usuarioAtual.value?.perfis ?? [])

export const podeAdministrarContas = computed(
  () => perfis.value.includes('AdministradorPrincipal'),
)

export const podeConsultarContas = computed(
  () => podeAdministrarContas.value || perfis.value.includes('AdministradorTI'),
)

export const podeVerTodosOsChamados = computed(
  () =>
    perfis.value.includes('AdministradorPrincipal') ||
    perfis.value.includes('AdministradorTI'),
)

export function perfisPodemAbrirChamados(lista = []) {
  return !lista.includes('AdministradorPrincipal') &&
    (lista.includes('AdministradorTI') || lista.includes('Funcionario'))
}

export const podeAbrirChamados = computed(() => perfisPodemAbrirChamados(perfis.value))

export function resolverVisaoChamados(visaoSolicitante) {
  if (!podeVerTodosOsChamados.value) {
    return 'meus';
  }

  if (podeAbrirChamados.value && visaoSolicitante === 'meus') {
    return 'meus';
  }

  return 'todos';
}
