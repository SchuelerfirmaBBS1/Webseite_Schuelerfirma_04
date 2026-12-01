import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import TermineView from '../views/TermineView.vue'
import ArchivView from '../views/ArchivView.vue'
import FrontpageView from '../views/FrontpageView.vue'
import ContactView from '../views/ContactView.vue'
import { useAuthStore } from '@/stores/auth'

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean
    /** Rendered inside the admin shell instead of the public header and footer */
    adminShell?: boolean
  }
}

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
      path: '/kontakt',
      name: 'kontakt',
      component: ContactView,
    },
    {
      path: '/admin/login',
      name: 'admin-login',
      // Admin pages are lazy-loaded, so public visitors never download them
      component: () => import('../views/admin/LoginView.vue'),
    },
    {
      // Admin shell; every management page is a child route (meta is inherited)
      path: '/admin',
      component: () => import('../components/admin/AdminLayout.vue'),
      meta: { requiresAuth: true, adminShell: true },
      children: [
        {
          path: '',
          name: 'admin',
          component: () => import('../views/admin/AdminDashboardView.vue'),
        },
      ],
    },
    {
      path: '/admin/passwort-aendern',
      name: 'admin-change-password',
      component: () => import('../views/admin/ChangePasswordView.vue'),
      meta: { requiresAuth: true },
    },
    ...devRoutes,
  ],
})

// The backend enforces access to admin data; this guard only keeps logged-out users off admin pages
router.beforeEach(async (to) => {
  const auth = useAuthStore()

  // The login page never waits for the session check: it opens at once and forwards
  // already logged-in users itself once the check is done (LoginView)
  if (to.name === 'admin-login') {
    return auth.loaded && auth.isLoggedIn ? { name: 'admin' } : true
  }

  if (to.meta.requiresAuth && !auth.loaded) {
    try {
      await auth.loadUser()
    } catch {
      // Backend unreachable or timed out: treat as logged out, the login page shows the error on submit
    }
  }

  if (to.meta.requiresAuth && !auth.isLoggedIn) {
    return { name: 'admin-login', query: { redirect: to.fullPath } }
  }
  // A temporary password must be changed first; the backend answers 403 to everything else anyway
  if (to.meta.requiresAuth && auth.mustChangePassword && to.name !== 'admin-change-password') {
    return { name: 'admin-change-password' }
  }
})

export default router
