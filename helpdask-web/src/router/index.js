import { createRouter, createWebHistory } from 'vue-router'
import ChamadosView from '../views/ChamadosView.vue'
import ChamadoDetalhesView from '../views/ChamadoDetalhesView.vue'
import LoginView from '../views/LoginView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    {
      path: '/',
      name: 'chamados',
      component: ChamadosView,
    },
    {
      path: '/chamados/:id',
      name: 'chamado-detalhes',
      component: ChamadoDetalhesView,
    },
    {
      path: '/entrar',
      name: 'login',
      component: LoginView,
    },
  ],
})

export default router
