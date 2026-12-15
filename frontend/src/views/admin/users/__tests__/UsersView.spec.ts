import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter, type Router } from 'vue-router'
import { defineComponent, h } from 'vue'
import { useAuthStore } from '@/stores/auth'
import type { AdminUser } from '@/api/users'
import UsersView from '../UsersView.vue'
import UserCreateModal from '../UserCreateModal.vue'
import UserEditModal from '../UserEditModal.vue'

// jsdom has no showModal/close on <dialog>; the content is rendered either way
const dialogProto = HTMLDialogElement.prototype as Partial<HTMLDialogElement>

const roles = [
  { roleId: 1, name: 'Admin', permissions: ['users.manage'] },
  { roleId: 2, name: 'User', permissions: ['events.create'] },
]

function user(overrides: Partial<AdminUser>): AdminUser {
  return {
    userId: 1,
    username: 'admin',
    email: 'admin@example.org',
    roleId: 1,
    role: 'Admin',
    isActive: true,
    mustChangePassword: false,
    lockedUntil: null,
    createdAt: '2026-11-20T09:00:00Z',
    lastLoginAt: '2026-12-01T14:30:00Z',
    ...overrides,
  }
}

const users = [
  user({}),
  user({ userId: 2, username: 'max', email: 'max@example.org', roleId: 2, role: 'User', lastLoginAt: null, mustChangePassword: true }),
]

const json = (body: unknown, status = 200) => Response.json(body, { status })
const problem = (status: number, body: object) =>
  Response.json(body, { status, headers: { 'Content-Type': 'application/problem+json' } })

/** Answers by URL and method; `overrides` win over the default list/roles answers. */
function mockApi(overrides: Record<string, () => Response> = {}) {
  const fetchMock = vi.fn(async (path: string, init?: RequestInit) => {
    const key = `${init?.method ?? 'GET'} ${path}`
    if (overrides[key]) return overrides[key]()
    if (key === 'GET /api/admin/users') return json(users)
    if (key === 'GET /api/admin/roles') return json(roles)
    return new Response(null, { status: 500 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const Empty = defineComponent({ render: () => h('div') })
let router: Router

async function mountView(): Promise<VueWrapper> {
  router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/admin', name: 'admin', component: Empty },
      { path: '/admin/login', name: 'admin-login', component: Empty },
      { path: '/admin/passwort-aendern', name: 'admin-change-password', component: Empty },
      { path: '/admin/benutzer', name: 'admin-users', component: UsersView },
    ],
  })
  await router.push('/admin/benutzer')
  const wrapper = mount(UsersView, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()
  return wrapper
}

beforeEach(() => {
  setActivePinia(createPinia())
  useAuthStore().user = {
    userId: 1,
    username: 'admin',
    email: 'admin@example.org',
    role: 'Admin',
    permissions: ['users.manage'],
    mustChangePassword: false,
  }
  document.cookie = 'XSRF-TOKEN=test-token; path=/'
  dialogProto.showModal = vi.fn(function (this: HTMLDialogElement) {
    this.setAttribute('open', '')
  })
  dialogProto.close = vi.fn(function (this: HTMLDialogElement) {
    this.removeAttribute('open')
  })
})

afterEach(() => {
  vi.unstubAllGlobals()
  document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/'
  delete dialogProto.showModal
  delete dialogProto.close
  document.body.innerHTML = ''
})

describe('UsersView', () => {
  it('lists the users with status, last login and the own account marked', async () => {
    mockApi()
    const wrapper = await mountView()
    const rows = wrapper.findAll('tbody tr').map((row) => row.text())

    expect(rows).toHaveLength(2)
    expect(rows[0]).toContain('admin (du)')
    expect(rows[0]).toContain('Aktiv')
    expect(rows[1]).toContain('Muss Passwort ändern')
    expect(rows[1]).toContain('noch nie')
    wrapper.unmount()
  })

  it('creates a user and shows the temporary password once', async () => {
    const fetchMock = mockApi({
      'POST /api/admin/users': () =>
        json({ user: users[1], temporaryPassword: 'Tmp-Pass-123!' }, 201),
    })
    const wrapper = await mountView()
    await wrapper.get('.base-section-head button').trigger('click')
    const modal = wrapper.getComponent(UserCreateModal)

    const [username, email] = modal.findAll('input')
    // Capitals are allowed in the field; the request always carries the lower-case name
    await username!.setValue('Max')
    await email!.setValue('max@example.org')
    await modal.get('form').trigger('submit')
    await flushPromises()

    const body = JSON.parse((fetchMock.mock.calls.find((call) => call[1]?.method === 'POST')![1] as RequestInit).body as string)
    expect(body).toEqual({ username: 'max', email: 'max@example.org', roleId: 2 })
    expect((modal.get('input[readonly]').element as HTMLInputElement).value).toBe('Tmp-Pass-123!')
    expect(modal.text()).toContain('nur jetzt sichtbar')
    wrapper.unmount()
  })

  it('shows the backend message when the name is taken', async () => {
    mockApi({
      'POST /api/admin/users': () =>
        problem(409, { title: 'Nicht möglich', detail: 'Der Benutzername ist schon vergeben.' }),
    })
    const wrapper = await mountView()
    await wrapper.get('.base-section-head button').trigger('click')
    const modal = wrapper.getComponent(UserCreateModal)

    const [username, email] = modal.findAll('input')
    await username!.setValue('max')
    await email!.setValue('max@example.org')
    await modal.get('form').trigger('submit')
    await flushPromises()

    expect(modal.get('[role="alert"]').text()).toBe('Der Benutzername ist schon vergeben.')
    expect(modal.find('input[readonly]').exists()).toBe(false)
    wrapper.unmount()
  })

  it('lets the own account change only its e-mail', async () => {
    mockApi()
    const wrapper = await mountView()

    await wrapper.findAll('tbody tr')[0]!.get('button').trigger('click')
    const modal = wrapper.getComponent(UserEditModal)

    expect(modal.get('select').attributes('disabled')).toBeDefined()
    expect(modal.get('input[type="checkbox"]').attributes('disabled')).toBeDefined()
    expect(modal.text()).not.toContain('Passwort zurücksetzen')
    const changeLink = modal.findAll('a').find((link) => link.text() === 'Passwort ändern')
    expect(changeLink?.attributes('href')).toBe('/admin/passwort-aendern')
    wrapper.unmount()
  })

  it('resets the password of another user only after confirming', async () => {
    const fetchMock = mockApi({
      'POST /api/admin/users/2/reset-password': () =>
        json({ temporaryPassword: 'Neu-Pass-456!', endedSessions: 2 }),
    })
    const wrapper = await mountView()
    await wrapper.findAll('tbody tr')[1]!.get('button').trigger('click')
    const modal = wrapper.getComponent(UserEditModal)

    const resetButton = modal.findAll('button').find((button) => button.text() === 'Passwort zurücksetzen')!
    await resetButton.trigger('click')
    expect(fetchMock.mock.calls.some((call) => String(call[0]).includes('reset-password'))).toBe(false)

    const confirm = modal.findAll('button').find((button) => button.text() === 'Ja, Passwort zurücksetzen')!
    await confirm.trigger('click')
    await flushPromises()

    expect((modal.get('input[readonly]').element as HTMLInputElement).value).toBe('Neu-Pass-456!')
    expect(modal.text()).toContain('2 Sitzungen wurden beendet.')
    wrapper.unmount()
  })

  it('sends the user to the login when the session has ended', async () => {
    mockApi({ 'GET /api/admin/users': () => new Response(null, { status: 401 }) })
    const wrapper = await mountView()

    expect(router.currentRoute.value.name).toBe('admin-login')
    expect(router.currentRoute.value.query.redirect).toBe('/admin/benutzer')
    expect(useAuthStore().isLoggedIn).toBe(false)
    expect(useAuthStore().notice).toBe('session-ended')
    wrapper.unmount()
  })
})
