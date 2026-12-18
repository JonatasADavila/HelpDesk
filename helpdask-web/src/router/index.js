import { createRouter, createWebHistory } from 'vue-router'
import ChamadosView from '../views/ChamadosView.vue'
import ChamadoDetalhesView from '../views/ChamadoDetalhesView.vue'
import ContasView from '../views/ContasView.vue'
import LoginView from '../views/LoginView.vue'
import { consultarSessao } from '../services/sessao'
import { podeConsultarContas } from '../services/permissoes'
import { podeVerTodosOsChamados } from '../services/permissoes'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/',
      name: 'chamados',
      component: ChamadosView,
      meta: { exigeLogin: true },
    },
    {
      path: '/chamados/:id',
      name: 'chamado-detalhes',
      component: ChamadoDetalhesView,
      meta: { exigeLogin: true },
    },
    {
      path: '/contas',
      name: 'contas',
      component: ContasView,
      meta: { exigeLogin: true, exigeConsultaContas: true },
    },
    {
      path: '/contas/:id',
      name: 'conta-detalhes',
      component: ContasView,
      props: true,
      meta: { exigeLogin: true, exigeConsultaContas: true },
    },
    {
      path: '/relatorios',
      name: 'relatorios',
      component: () => import('../views/RelatoriosView.vue'),
      meta: { exigeLogin: true, exigeRelatorios: true },
    },
    {
      path: '/entrar',
      name: 'login',
      component: LoginView,
    },
  ],
})

router.beforeEach(async (destino) => {
  try {
    const usuario = await consultarSessao()

    if (destino.meta.exigeLogin && !usuario) {
      return { name: 'login' }
    }

    if (destino.meta.exigeRelatorios && !podeVerTodosOsChamados.value) {
      return { name: 'chamados' }
    }

    if (destino.meta.exigeConsultaContas && !podeConsultarContas.value) {
      return { name: 'chamados' }
    }

    if (destino.name === 'login' && usuario) {
      return { name: 'chamados' }
    }

    return true
  } catch (falha) {
    console.error('Falha ao verificar acesso:', falha)

    if (destino.name === 'login') {
      return true
    }

    return { name: 'login' }
  }
})

export default router
