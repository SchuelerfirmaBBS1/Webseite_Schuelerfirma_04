
import { createRouter, createWebHistory } from 'vue-router'
import TermineView from '../views/TermineView.vue'
import ArchivView from '../views/ArchivView.vue'
import FrontpageView from '../views/FrontpageView.vue'
import ProductsView from '../views/ProductsView.vue'
import WasserquizView from '../views/WasserquizView.vue'
import ImpressumView from '../views/ImpressumView.vue'
import DatenschutzView from '../views/DatenschutzView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  scrollBehavior(to, from, savedPosition) {
  if (savedPosition) {
    return savedPosition
  }

  if (to.hash) {
    return {
      el: to.hash,
      behavior: 'smooth',
      top: 20,
    }
  }

  return { top: 0 }
},
  routes: [
    {
  path: '/',
  name: 'startseite',
  component: FrontpageView,
    },
    {
      path: '/termine',
      name: 'termine',
      component: TermineView,
    },
    {
      path: '/archiv',
      name: 'archiv',
      component: ArchivView,
    },
        {
      path: '/produkte',
      name: 'produkte',
      component: ProductsView,
    },

    {
      path: '/wasserquiz',
      name: 'wasserquiz',
      component: WasserquizView,
    },
    {
      path: '/impressum',
      name: 'impressum',
      component: ImpressumView,
    },
    {
      path: '/datenschutz',
      name: 'datenschutz',
      component: DatenschutzView,
    },
  ],
})

export default router
