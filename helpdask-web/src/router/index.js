import { createRouter, createWebHistory } from 'vue-router'
import ChamadosView from '../views/ChamadosView.vue'
import ChamadoDetalhesView from '../views/ChamadoDetalhesView.vue'
import LoginView from '../views/LoginView.vue'
import { consultarSessao } from '../services/sessao'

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
      return { name: 'login'}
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

    return { name: 'login'}
  }
})
export default router
