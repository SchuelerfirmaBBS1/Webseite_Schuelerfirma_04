import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia, type Pinia } from 'pinia'
import { createMemoryHistory, createRouter, RouterView, type Router } from 'vue-router'
import { defineComponent, h } from 'vue'
import { useAuthStore } from '@/stores/auth'
import type { MeResponse } from '@/api/auth'
import App from '@/App.vue'
import AdminLayout from '../AdminLayout.vue'
import AdminDashboardView from '@/views/admin/AdminDashboardView.vue'
import { adminAreas, visibleAreas } from '../adminAreas'

// Permissions of the role "User" in the backend's appsettings.json
const userPermissions = [
  'events.create',
  'events.update',
  'images.upload',
  'products.read',
  'products.toggle-price-visibility',
]

const admin: MeResponse = {
  userId: 1,
  username: 'admin',
  email: 'admin@example.org',
  role: 'Admin',
  permissions: [...new Set(adminAreas.flatMap((area) => area.permissions))].sort(),
  mustChangePassword: false,
}

const Empty = defineComponent({ render: () => h('div') })
// Root like App.vue without header and footer: renders whatever the route matches
const Root = defineComponent({ render: () => h(RouterView) })

let pinia: Pinia
let router: Router

function makeRouter(): Router {
  return createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: Empty },
      { path: '/admin/login', name: 'admin-login', component: Empty },
      {
        path: '/admin',
        component: AdminLayout,
        meta: { adminShell: true },
        children: [
          { path: '', name: 'admin', component: AdminDashboardView },
          { path: 'passwort-aendern', name: 'admin-change-password', component: Empty },
          { path: 'benutzer', name: 'admin-users', component: Empty },
          { path: 'termine', name: 'admin-events', component: Empty },
          { path: 'produkte', name: 'admin-products', component: Empty },
          { path: 'kontaktanfragen', name: 'admin-contact-requests', component: Empty },
        ],
      },
    ],
  })
}

async function mountAt(path: string, component: object = Root) {
  await router.push(path)
  return mount(component, {
    global: { plugins: [pinia, router], stubs: { AppHeader: true, AppFooter: true, AppBottomNav: true } },
  })
}

beforeEach(() => {
  pinia = createPinia()
  setActivePinia(pinia)
  router = makeRouter()
  document.cookie = 'XSRF-TOKEN=test-token; path=/'
})

afterEach(() => {
  vi.unstubAllGlobals()
  document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/'
})

describe('visibleAreas', () => {
  it('shows an area if the user has any of its permissions', () => {
    const can = (permission: string) => userPermissions.includes(permission)

    expect(visibleAreas(can).map((area) => area.id)).toEqual(['events', 'products'])
  })

  it('shows every area to a user with all permissions', () => {
    expect(visibleAreas(() => true)).toHaveLength(adminAreas.length)
  })
})

describe('AdminDashboardView', () => {
  it('greets the user and shows only the permitted areas', async () => {
    useAuthStore().user = { ...admin, role: 'User', permissions: userPermissions }

    const wrapper = await mountAt('/admin')
    const tiles = wrapper.findAll('.admin-dashboard h2').map((heading) => heading.text())

    expect(wrapper.find('h1').text()).toContain('admin.')
    expect(tiles).toEqual(['Termine', 'Produkte'])
    expect(wrapper.text()).not.toContain('Benutzer')
  })

  it('links built areas and marks the others as coming soon, without a link', async () => {
    useAuthStore().user = admin

    const wrapper = await mountAt('/admin')
    const dashboard = wrapper.find('.admin-dashboard')
    const built = adminAreas.filter((area) => area.to)

    expect(dashboard.findAll('h2')).toHaveLength(adminAreas.length)
    expect(dashboard.findAll('a').map((link) => link.text())).toEqual(built.map((area) => area.title))
    expect(dashboard.findAll('.base-sticker')).toHaveLength(adminAreas.length - built.length)
  })

  it('explains an empty dashboard', async () => {
    useAuthStore().user = { ...admin, role: 'Gast', permissions: [] }

    const wrapper = await mountAt('/admin')

    expect(wrapper.find('[role="status"]').text()).toContain('noch kein Bereich freigeschaltet')
  })
})

describe('AdminLayout', () => {
  it('lists Übersicht and the permitted areas in the navigation', async () => {
    useAuthStore().user = { ...admin, role: 'User', permissions: userPermissions }

    const wrapper = await mountAt('/admin')
    const items = wrapper.findAll('.admin-nav__list li').map((item) => item.text())

    expect(items).toEqual(['Übersicht', 'Termine', 'Produkte'])
  })

  it('hides the areas while a temporary password must be changed', async () => {
    useAuthStore().user = { ...admin, permissions: [], mustChangePassword: true }

    const wrapper = await mountAt('/admin/passwort-aendern')

    expect(wrapper.find('.admin-nav__list').exists()).toBe(false)
    expect(wrapper.text()).not.toContain('Passwort ändern')
    expect(wrapper.text()).toContain('Abmelden')
  })

  it('offers no password change in the top bar or menu (it lives in the own account in Benutzer)', async () => {
    useAuthStore().user = admin

    const wrapper = await mountAt('/admin')

    expect(wrapper.find('.admin-bar').text()).not.toContain('Passwort ändern')
    expect(wrapper.find('.admin-nav').text()).not.toContain('Passwort ändern')
  })

  it('opens and closes the phone menu', async () => {
    useAuthStore().user = admin
    const wrapper = await mountAt('/admin')
    const toggle = wrapper.find('.admin-bar__menu-toggle')

    expect(toggle.attributes('aria-expanded')).toBe('false')
    await toggle.trigger('click')
    expect(toggle.attributes('aria-expanded')).toBe('true')
    expect(wrapper.find('#admin-nav').classes()).toContain('is-open')
  })

  it('logs out and goes to the login page', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })))
    useAuthStore().user = admin
    const wrapper = await mountAt('/admin')

    await wrapper.find('.admin-bar__account button').trigger('click')
    await flushPromises()

    expect(useAuthStore().isLoggedIn).toBe(false)
    expect(router.currentRoute.value.name).toBe('admin-login')
  })
})

describe('App frame', () => {
  // jsdom has no showModal/close on <dialog>; the cookie consent dialog opens on public pages
  const dialogProto = HTMLDialogElement.prototype as Partial<HTMLDialogElement>

  beforeEach(() => {
    localStorage.clear()
    dialogProto.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '')
    })
    dialogProto.close = vi.fn(function (this: HTMLDialogElement) {
      this.removeAttribute('open')
    })
  })

  afterEach(() => {
    delete dialogProto.showModal
    delete dialogProto.close
  })

  it('shows the public header, footer and cookie consent outside the admin shell only', async () => {
    useAuthStore().user = admin

    const root = document.documentElement
    const publicPage = await mountAt('/', App)
    expect(publicPage.findComponent({ name: 'AppHeader' }).exists()).toBe(true)
    expect(publicPage.findComponent({ name: 'AppFooter' }).exists()).toBe(true)
    expect(publicPage.findComponent({ name: 'CookieConsent' }).exists()).toBe(true)
    // The sticky header's height feeds scroll-padding-top, so anchor targets stay visible
    expect(root.style.getPropertyValue('--header-height')).toMatch(/^\d+px$/)

    await router.push('/admin')
    await flushPromises()
    expect(publicPage.findComponent({ name: 'AppHeader' }).exists()).toBe(false)
    expect(publicPage.findComponent({ name: 'AppFooter' }).exists()).toBe(false)
    expect(publicPage.findComponent({ name: 'CookieConsent' }).exists()).toBe(false)
    expect(root.style.getPropertyValue('--header-height')).toBe('')
    publicPage.unmount()
  })
})
