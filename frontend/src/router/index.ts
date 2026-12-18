import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean
    /** Rendered inside the admin shell instead of the public header and footer */
    adminShell?: boolean
    /** Permission the page needs (UX only, the backend checks every request); without it: dashboard */
    permission?: string
    /** Name of the page in the browser tab: "<title> – PRINT&BITE"; without it only the site name */
    title?: string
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
        meta: { title: 'Styleguide' },
      },
    ]
  : []

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    // Legal pages, linked from the footer on every public page
    {
      path: '/impressum',
      name: 'impressum',
      component: () => import('../views/ImpressumView.vue'),
      meta: { title: 'Impressum' },
    },
    {
      path: '/datenschutz',
      name: 'datenschutz',
      component: () => import('../views/DatenschutzView.vue'),
      meta: { title: 'Datenschutz' },
    },
    {
      path: '/',
      name: 'home',
      component: () => import('../views/FrontpageView.vue'),
    },
    {
      path: '/termine',
      name: 'termine',
      component: () => import('../views/TermineView.vue'),
      meta: { title: 'Termine' },
    },
    {
      path: '/archiv',
      name: 'archiv',
      component: () => import('../views/ArchivView.vue'),
      meta: { title: 'Archiv' },
    },
    {
      path: '/ueber-uns',
      name: 'ueber-uns',
      component: () => import('../views/AboutView.vue'),
      meta: { title: 'Über uns' },
    },
    {
      path: '/produkte',
      name: 'produkte',
      component: () => import('../views/ProductPageView.vue'),
      meta: { title: 'Produkte' },
    },
    {
      path: '/kontakt',
      name: 'kontakt',
      component: () => import('../views/ContactView.vue'),
      meta: { title: 'Kontakt' },
    },
    {
      path: '/admin/login',
      name: 'admin-login',
      // Admin pages are lazy-loaded, so public visitors never download them
      component: () => import('../views/admin/LoginView.vue'),
      meta: { title: 'Team-Login' },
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
          meta: { title: 'Intern' },
        },
        {
          path: 'benutzer',
          name: 'admin-users',
          component: () => import('../views/admin/users/UsersView.vue'),
          meta: { title: 'Benutzer', permission: 'users.manage' },
        },
        {
          path: 'termine',
          name: 'admin-events',
          component: () => import('../views/admin/events/EventsView.vue'),
          // Editing is the core of the page (and the admin event endpoint needs it); every role that may
          // create events may also update them (backend appsettings)
          meta: { title: 'Termine verwalten', permission: 'events.update' },
        },
        {
          path: 'produkte',
          name: 'admin-products',
          component: () => import('../views/admin/products/ProductsView.vue'),
          meta: { title: 'Produkte verwalten', permission: 'products.read' },
        },
        {
          path: 'kontaktanfragen',
          name: 'admin-contact-requests',
          component: () => import('../views/admin/contact-requests/ContactRequestsView.vue'),
          meta: { title: 'Kontaktanfragen', permission: 'contact-requests.read' },
        },
        {
          path: 'passwort-aendern',
          name: 'admin-change-password',
          component: () => import('../views/admin/ChangePasswordView.vue'),
          meta: { title: 'Passwort ändern' },
        },
      ],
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
  if (to.meta.permission && !auth.can(to.meta.permission)) {
    return { name: 'admin' }
  }
})

/* Browser tab: "Termine – PRINT&BITE"; the front page shows the site name with the school */
const SITE_NAME = 'PRINT&BITE'
router.afterEach((to) => {
  document.title = to.meta.title
    ? `${to.meta.title} – ${SITE_NAME}`
    : `${SITE_NAME} – Schülerunternehmen der BBS I Lüneburg`
})

export default router
