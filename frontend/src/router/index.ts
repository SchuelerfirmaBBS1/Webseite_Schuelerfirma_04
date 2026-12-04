import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'

// Dev-only pages. import.meta.env.DEV is replaced by `false` in production builds,
// so these routes and their components are dropped from the bundle entirely.
const devRoutes: RouteRecordRaw[] = import.meta.env.DEV
  ? [
      {
        path: '/styleguide',
        name: 'styleguide',
        component: () => import('../views/dev/StyleguideView.vue'),
      },
    ]
  : []

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [...devRoutes],
})

export default router
