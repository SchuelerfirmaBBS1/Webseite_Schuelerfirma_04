import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import { useAuthStore } from '@/stores/auth'
import type { ContactRequest, ContactRequestSummary } from '@/api/contactRequests'
import ContactRequestsView from '../ContactRequestsView.vue'
import ContactRequestModal from '../ContactRequestModal.vue'

// jsdom has no showModal/close on <dialog>; the content is rendered either way
const dialogProto = HTMLDialogElement.prototype as Partial<HTMLDialogElement>

const summary: ContactRequestSummary = {
  contactRequestId: 7,
  firstName: 'Mia',
  lastName: 'Muster',
  email: 'mia@example.org',
  subject: 'Bestellung Schlüsselanhänger',
  createdAt: '2026-12-18T09:15:00Z',
  status: 'New',
}
const request: ContactRequest = { ...summary, message: 'Hallo,\n<b>zehn Stück</b> bitte.' }

const json = (body: unknown, status = 200) => Response.json(body, { status })
const page = (items: ContactRequestSummary[]) => json({ items, page: 1, pageSize: 20, totalCount: items.length })

/** Answers by method and URL; `overrides` win over the default answers. */
function mockApi(overrides: Record<string, () => Response> = {}) {
  const fetchMock = vi.fn(async (path: string, init?: RequestInit) => {
    const key = `${init?.method ?? 'GET'} ${path}`
    if (overrides[key]) return overrides[key]()
    if (key === 'GET /api/admin/contact-requests?status=New&page=1&pageSize=20') return page([summary])
    if (key === 'GET /api/admin/contact-requests?status=Done&page=1&pageSize=20') return page([])
    if (key === 'GET /api/admin/contact-requests/7') return json(request)
    if (key === 'GET /api/admin/settings') return json({ contactEmail: null })
    return new Response(null, { status: 500 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const callsTo = (fetchMock: ReturnType<typeof mockApi>, method: string, path: string) =>
  fetchMock.mock.calls.filter((call) => call[0] === path && (call[1]?.method ?? 'GET') === method)

const allPermissions = [
  'contact-requests.read',
  'contact-requests.update',
  'contact-requests.delete',
  'emails.manage',
  'settings.manage',
]

function loginWith(permissions: string[]) {
  useAuthStore().user = {
    userId: 1,
    username: 'admin',
    email: 'admin@example.org',
    role: 'Admin',
    permissions,
    mustChangePassword: false,
  }
}

const Empty = defineComponent({ render: () => h('div') })

async function mountView(): Promise<VueWrapper> {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/admin', name: 'admin', component: Empty },
      { path: '/admin/login', name: 'admin-login', component: Empty },
      { path: '/admin/kontaktanfragen', name: 'admin-contact-requests', component: ContactRequestsView },
    ],
  })
  await router.push('/admin/kontaktanfragen')
  const wrapper = mount(ContactRequestsView, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()
  return wrapper
}

const button = (wrapper: VueWrapper, text: string) =>
  wrapper.findAll('button').find((candidate) => candidate.text().startsWith(text))!

async function openFirst(wrapper: VueWrapper) {
  await button(wrapper, 'Öffnen').trigger('click')
  await flushPromises()
  return wrapper.getComponent(ContactRequestModal)
}

beforeEach(() => {
  setActivePinia(createPinia())
  loginWith(allPermissions)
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

describe('ContactRequestsView', () => {
  it('lists the new requests and switches to the archive', async () => {
    const fetchMock = mockApi()
    const wrapper = await mountView()

    expect(wrapper.text()).toContain('Mia Muster')
    expect(wrapper.text()).toContain('Bestellung Schlüsselanhänger')

    await button(wrapper, 'Archiv').trigger('click')
    await flushPromises()
    expect(callsTo(fetchMock, 'GET', '/api/admin/contact-requests?status=Done&page=1&pageSize=20')).toHaveLength(1)
    expect(wrapper.text()).toContain('Das Archiv ist leer.')
    wrapper.unmount()
  })

  it('shows the message as plain text, never as HTML', async () => {
    mockApi()
    const wrapper = await mountView()
    const modal = await openFirst(wrapper)

    const message = modal.get('.request__message')
    expect(message.text()).toContain('<b>zehn Stück</b>')
    expect(message.find('b').exists()).toBe(false)
    expect(modal.get('a[href^="mailto:"]').attributes('href')).toBe('mailto:mia@example.org')
    wrapper.unmount()
  })

  it('archives a request and reloads the list', async () => {
    const fetchMock = mockApi({ 'PUT /api/admin/contact-requests/7/status': () => new Response(null, { status: 204 }) })
    const wrapper = await mountView()
    const modal = await openFirst(wrapper)

    await button(wrapper, 'Archivieren').trigger('click')
    await flushPromises()

    const [call] = callsTo(fetchMock, 'PUT', '/api/admin/contact-requests/7/status')
    expect(JSON.parse(call![1]!.body as string)).toEqual({ status: 'Done' })
    expect(modal.get('dialog').attributes('open')).toBeUndefined()
    expect(callsTo(fetchMock, 'GET', '/api/admin/contact-requests?status=New&page=1&pageSize=20')).toHaveLength(2)
    wrapper.unmount()
  })

  it('deletes a request only after confirming', async () => {
    const fetchMock = mockApi({ 'DELETE /api/admin/contact-requests/7': () => new Response(null, { status: 204 }) })
    const wrapper = await mountView()
    await openFirst(wrapper)

    await button(wrapper, 'Löschen').trigger('click')
    expect(callsTo(fetchMock, 'DELETE', '/api/admin/contact-requests/7')).toHaveLength(0)
    await button(wrapper, 'Ja, löschen').trigger('click')
    await flushPromises()

    expect(callsTo(fetchMock, 'DELETE', '/api/admin/contact-requests/7')).toHaveLength(1)
    wrapper.unmount()
  })

  it('saves the contact address and says how many waiting mails go out', async () => {
    const fetchMock = mockApi({
      'PUT /api/admin/settings': () => json({ contactEmail: 'team@example.org', requeuedEmails: 2 }),
    })
    const wrapper = await mountView()

    expect(wrapper.text()).toContain('Noch keine Adresse hinterlegt')
    await wrapper.get('input[type="email"]').setValue('team@example.org')
    await wrapper.get('.contact-email form').trigger('submit')
    await flushPromises()

    const [call] = callsTo(fetchMock, 'PUT', '/api/admin/settings')
    expect(JSON.parse(call![1]!.body as string)).toEqual({ contactEmail: 'team@example.org' })
    expect(wrapper.text()).toContain('2 wartende Mails werden jetzt verschickt')
    expect(wrapper.text()).toContain('team@example.org')
    wrapper.unmount()
  })

  it('hides the address box and the actions without the permissions', async () => {
    loginWith(['contact-requests.read'])
    const fetchMock = mockApi()
    const wrapper = await mountView()

    expect(wrapper.find('.contact-email').exists()).toBe(false)
    expect(callsTo(fetchMock, 'GET', '/api/admin/settings')).toHaveLength(0)
    const modal = await openFirst(wrapper)
    const labels = modal.findAll('button').map((candidate) => candidate.text())
    expect(labels).not.toContain('Archivieren')
    expect(labels).not.toContain('Löschen')
    expect(labels).not.toContain('Benachrichtigung erneut senden')
    wrapper.unmount()
  })
})
