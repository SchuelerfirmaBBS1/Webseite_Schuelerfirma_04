import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia, type Pinia } from 'pinia'
import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import { defineComponent } from 'vue'
import { useAuthStore } from '@/stores/auth'
import LoginView from '../LoginView.vue'
import ChangePasswordView from '../ChangePasswordView.vue'

const me = {
  userId: 1,
  username: 'admin',
  email: 'admin@example.org',
  role: 'Admin',
  permissions: ['users.manage'],
  mustChangePassword: false,
}

const Empty = defineComponent({ template: '<div />' })

function makeRouter(): Router {
  return createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/admin', name: 'admin', component: Empty },
      { path: '/admin/login', name: 'admin-login', component: Empty },
      { path: '/admin/passwort-aendern', name: 'admin-change-password', component: Empty },
    ],
  })
}

const problem = (status: number, body: object) =>
  Response.json(body, { status, headers: { 'Content-Type': 'application/problem+json' } })

let pinia: Pinia
let router: Router

async function mountView(view: typeof LoginView | typeof ChangePasswordView, path: string) {
  await router.push(path)
  return mount(view, { global: { plugins: [pinia, router] } })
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

describe('LoginView', () => {
  beforeEach(() => {
    // Session already checked and logged out, so mounting does not call /me
    useAuthStore().loaded = true
  })

  async function submitLogin(wrapper: Awaited<ReturnType<typeof mountView>>) {
    const [username, password] = wrapper.findAll('input')
    await username!.setValue('admin')
    await password!.setValue('Startpasswort-2026!')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
  }

  it('shows the notice left by a password change once', async () => {
    useAuthStore().notice = 'password-changed'

    const wrapper = await mountView(LoginView, '/admin/login')

    expect(wrapper.find('[role="status"]').text()).toContain('Passwort geändert')
    expect(useAuthStore().notice).toBeNull()
  })

  it('shows the same message for every rejected login and clears the password', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(new Response(null, { status: 204 }))
        .mockResolvedValueOnce(problem(401, { title: 'Anmeldung fehlgeschlagen' })),
    )
    const wrapper = await mountView(LoginView, '/admin/login')

    await submitLogin(wrapper)

    expect(wrapper.find('[role="alert"]').text()).toBe('Benutzername oder Passwort ist falsch.')
    expect((wrapper.findAll('input')[1]!.element as HTMLInputElement).value).toBe('')
  })

  it('tells how long to wait after too many attempts', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(new Response(null, { status: 204 }))
        .mockResolvedValueOnce(new Response(null, { status: 429, headers: { 'Retry-After': '45' } })),
    )
    const wrapper = await mountView(LoginView, '/admin/login')

    await submitLogin(wrapper)

    expect(wrapper.find('[role="alert"]').text()).toContain('in 45 Sekunden')
  })

  it('checks the session on its own and forwards users who are still logged in', async () => {
    useAuthStore().loaded = false
    vi.stubGlobal('fetch', vi.fn().mockResolvedValueOnce(Response.json(me)))

    await mountView(LoginView, '/admin/login?redirect=/admin/passwort-aendern')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('admin-change-password')
  })

  it('stays on the login page when the backend is unreachable', async () => {
    useAuthStore().loaded = false
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))

    await mountView(LoginView, '/admin/login')
    await flushPromises()

    expect(router.currentRoute.value.name).toBe('admin-login')
  })

  it('goes to the admin area after a successful login', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn()
        .mockResolvedValueOnce(new Response(null, { status: 204 }))
        .mockResolvedValueOnce(new Response(null, { status: 204 }))
        .mockResolvedValueOnce(Response.json(me)),
    )
    const wrapper = await mountView(LoginView, '/admin/login')

    await submitLogin(wrapper)

    expect(router.currentRoute.value.name).toBe('admin')
  })
})

describe('ChangePasswordView', () => {
  async function fill(
    wrapper: Awaited<ReturnType<typeof mountView>>,
    values: [string, string, string],
  ) {
    const inputs = wrapper.findAll('input')
    for (const [index, value] of values.entries()) {
      await inputs[index]!.setValue(value)
    }
    await wrapper.find('form').trigger('submit')
    await flushPromises()
  }

  it('checks the repetition before asking the backend', async () => {
    const fetchMock = vi.fn()
    vi.stubGlobal('fetch', fetchMock)
    useAuthStore().user = me
    const wrapper = await mountView(ChangePasswordView, '/admin/passwort-aendern')

    await fill(wrapper, ['Old-Password-1!', 'New-Password-2!', 'New-Password-3!'])

    expect(wrapper.text()).toContain('stimmen nicht überein')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('shows the backend messages at the matching field', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValueOnce(
        problem(400, { errors: { CurrentPassword: ['Das aktuelle Passwort ist falsch.'] } }),
      ),
    )
    useAuthStore().user = me
    const wrapper = await mountView(ChangePasswordView, '/admin/passwort-aendern')

    await fill(wrapper, ['Wrong-Password-1!', 'New-Password-2!', 'New-Password-2!'])

    const currentInput = wrapper.findAll('input')[0]!
    expect(currentInput.attributes('aria-invalid')).toBe('true')
    expect(wrapper.text()).toContain('Das aktuelle Passwort ist falsch.')
    expect(router.currentRoute.value.name).toBe('admin-change-password')
  })

  it('goes to the login after a successful change', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValueOnce(new Response(null, { status: 204 })))
    useAuthStore().user = me
    const wrapper = await mountView(ChangePasswordView, '/admin/passwort-aendern')

    await fill(wrapper, ['Old-Password-1!', 'New-Password-2!', 'New-Password-2!'])

    expect(router.currentRoute.value.name).toBe('admin-login')
    expect(useAuthStore().notice).toBe('password-changed')
  })

  it('offers logout instead of cancel while the change is forced', async () => {
    useAuthStore().user = { ...me, permissions: [], mustChangePassword: true }
    const forced = await mountView(ChangePasswordView, '/admin/passwort-aendern')
    expect(forced.text()).toContain('vorläufigen Passwort')
    expect(forced.text()).toContain('Abmelden')
    expect(forced.text()).not.toContain('Abbrechen')

    useAuthStore().user = me
    const voluntary = mount(ChangePasswordView, { global: { plugins: [pinia, router] } })
    expect(voluntary.text()).toContain('Abbrechen')
    expect(voluntary.text()).not.toContain('Abmelden')
  })
})
