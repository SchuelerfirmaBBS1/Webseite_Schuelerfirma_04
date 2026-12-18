import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { type DOMWrapper, flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import { useAuthStore } from '@/stores/auth'
import type { AdminEvent, PublicEvent } from '@/api/events'
import type { AdminImage } from '@/api/images'
import AdminImagesEditor from '@/components/admin/AdminImagesEditor.vue'
import EventsView from '../EventsView.vue'
import EventEditModal from '../EventEditModal.vue'

// jsdom has no showModal/close on <dialog>; the content is rendered either way
const dialogProto = HTMLDialogElement.prototype as Partial<HTMLDialogElement>

const fields = {
  name: 'Weihnachtsmarkt',
  description: null,
  location: 'BBS I Lüneburg',
  startDate: '2026-12-05',
  startTime: '14:00',
  endDate: null,
  endTime: '18:00',
}

const upcoming: PublicEvent[] = [{ ...fields, id: 1, images: [] }]
const past: PublicEvent[] = [
  {
    ...fields,
    id: 2,
    name: 'Tag der offenen Tür',
    startDate: '2026-11-21',
    startTime: null,
    endTime: null,
    images: [{ url: '/api/public/events/2/images/20/file', description: 'Unser Stand', isPrimary: true }],
  },
]

function image(overrides: Partial<AdminImage>): AdminImage {
  return {
    imageId: 20,
    fileName: 'stand.jpg',
    description: 'Unser Stand',
    contentType: 'image/jpeg',
    length: 1000,
    sortOrder: 0,
    isPrimary: true,
    url: '/api/public/events/2/images/20/file',
    ...overrides,
  }
}

const adminEvent = (overrides: Partial<AdminEvent> = {}): AdminEvent => ({
  ...fields,
  eventId: 1,
  images: [],
  ...overrides,
})

const json = (body: unknown, status = 200) => Response.json(body, { status })

/** Answers by URL and method; `overrides` win over the default answers. */
function mockApi(overrides: Record<string, () => Response> = {}) {
  const fetchMock = vi.fn(async (path: string, init?: RequestInit) => {
    const key = `${init?.method ?? 'GET'} ${path}`
    if (overrides[key]) return overrides[key]()
    if (key === 'GET /api/public/events?mode=upcoming') return json(upcoming)
    if (key === 'GET /api/public/events?mode=past') return json(past)
    if (key === 'GET /api/admin/events/1') return json(adminEvent())
    if (key === 'GET /api/admin/events/2') return json(adminEvent({ ...past[0], eventId: 2, images: [image({})] }))
    return new Response(null, { status: 500 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const callsTo = (fetchMock: ReturnType<typeof mockApi>, method: string, path: string) =>
  fetchMock.mock.calls.filter((call) => call[0] === path && (call[1]?.method ?? 'GET') === method)

// Permissions of the role "User" in the backend's appsettings.json
const userPermissions = ['events.create', 'events.update', 'images.upload', 'images.update', 'images.delete']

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
      { path: '/admin/termine', name: 'admin-events', component: EventsView },
    ],
  })
  await router.push('/admin/termine')
  const wrapper = mount(EventsView, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()
  return wrapper
}

const button = (wrapper: VueWrapper, text: string) =>
  wrapper.findAll('button').find((candidate) => candidate.text().startsWith(text))!

/** The control of the field (or checkbox) whose label starts with `label` */
function control(modal: Pick<DOMWrapper<Element>, 'findAll' | 'get'>, label: string) {
  const match = modal.findAll('label').find((candidate) => candidate.text().startsWith(label))
  if (!match) throw new Error(`No field labelled ${label}`)
  return modal.get(`[id="${match.attributes('for')}"]`)
}

async function openEdit(wrapper: VueWrapper, index: number) {
  await wrapper.findAll('button').filter((b) => b.text().startsWith('Bearbeiten'))[index]!.trigger('click')
  await flushPromises()
  return wrapper.getComponent(EventEditModal)
}

beforeEach(() => {
  setActivePinia(createPinia())
  loginWith([...userPermissions, 'events.delete'])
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

describe('EventsView', () => {
  it('lists upcoming and past events with their date', async () => {
    mockApi()
    const wrapper = await mountView()
    const groups = wrapper.findAll('section.event-group')

    expect(groups.map((group) => group.get('h2').text())).toEqual(['Kommende Termine', 'Vergangene Termine'])
    expect(groups[0]!.text()).toContain('Weihnachtsmarkt')
    expect(groups[0]!.text()).toContain('Sa., 5. Dezember 2026, 14:00 bis 18:00 Uhr')
    expect(groups[1]!.text()).toContain('Tag der offenen Tür')
    expect(groups[1]!.find('img').attributes('src')).toBe('/api/public/events/2/images/20/file')
    wrapper.unmount()
  })

  it('creates an event with local dates and times and stays open for photos', async () => {
    const fetchMock = mockApi({ 'POST /api/admin/events': () => json(adminEvent({ eventId: 3 }), 201) })
    const wrapper = await mountView()

    await button(wrapper, 'Termin anlegen').trigger('click')
    await flushPromises()
    const modal = wrapper.getComponent(EventEditModal)
    await control(modal, 'Name').setValue('Weihnachtsmarkt')
    await control(modal, 'Ort').setValue('BBS I Lüneburg')
    await control(modal, 'Datum').setValue('2026-12-05')
    await control(modal, 'Mit Uhrzeit').setValue(true)
    await control(modal, 'Beginn').setValue('14:00')
    await control(modal, 'Ende').setValue('18:00')
    await modal.get('form').trigger('submit')
    await flushPromises()

    const [call] = callsTo(fetchMock, 'POST', '/api/admin/events')
    expect(JSON.parse(call![1]!.body as string)).toEqual({
      name: 'Weihnachtsmarkt',
      location: 'BBS I Lüneburg',
      description: null,
      startDate: '2026-12-05',
      startTime: '14:00',
      endDate: null,
      endTime: '18:00',
    })
    expect(modal.text()).toContain('Jetzt kannst du Fotos hochladen')
    expect(modal.findComponent(AdminImagesEditor).exists()).toBe(true)
    wrapper.unmount()
  })

  it('shows only the date at first; times and the last day on request', async () => {
    mockApi()
    const wrapper = await mountView()
    await button(wrapper, 'Termin anlegen').trigger('click')
    await flushPromises()
    const modal = wrapper.getComponent(EventEditModal)
    const labels = () => modal.findAll('label').map((label) => label.text().replace('*', '').trim())

    expect(labels()).not.toContain('Mit Uhrzeit (sonst ganztägig)')
    await control(modal, 'Datum').setValue('2026-12-05')
    expect(labels()).toContain('Mit Uhrzeit (sonst ganztägig)')
    expect(labels()).not.toContain('Beginn')

    await control(modal, 'Mit Uhrzeit').setValue(true)
    expect(labels()).toContain('Beginn')
    expect(labels()).not.toContain('Ende (optional)')
    await control(modal, 'Beginn').setValue('10:00')
    expect(labels()).toContain('Ende (optional)')

    await control(modal, 'Geht über mehrere Tage').setValue(true)
    expect(labels()).toEqual(expect.arrayContaining(['Erster Tag', 'Letzter Tag']))
    wrapper.unmount()
  })

  it('opens an event with times ticked and clears them when unticked', async () => {
    mockApi()
    const wrapper = await mountView()
    const modal = await openEdit(wrapper, 0)

    expect((control(modal, 'Mit Uhrzeit').element as HTMLInputElement).checked).toBe(true)
    expect((control(modal, 'Ende').element as HTMLInputElement).value).toBe('18:00')
    await control(modal, 'Mit Uhrzeit').setValue(false)
    expect(modal.findAll('label').some((label) => label.text().startsWith('Beginn'))).toBe(false)

    await control(modal, 'Mit Uhrzeit').setValue(true)
    expect((control(modal, 'Beginn').element as HTMLInputElement).value).toBe('')
    wrapper.unmount()
  })

  it('shows the backend message at the field', async () => {
    mockApi({
      'PUT /api/admin/events/1': () =>
        json({ title: 'Ungültig', errors: { EndTime: ['Die Endzeit darf nicht vor der Startzeit liegen.'] } }, 400),
    })
    const wrapper = await mountView()
    const modal = await openEdit(wrapper, 0)

    await modal.get('form').trigger('submit')
    await flushPromises()

    expect(modal.text()).toContain('Die Endzeit darf nicht vor der Startzeit liegen.')
    expect(modal.get('dialog').attributes('open')).toBeDefined()
    wrapper.unmount()
  })

  it('uploads photos to the event', async () => {
    const uploaded = image({ imageId: 21, sortOrder: 1, isPrimary: false, description: null })
    const fetchMock = mockApi({ 'POST /api/admin/events/2/images': () => json([uploaded], 201) })
    const wrapper = await mountView()
    const modal = await openEdit(wrapper, 1)

    const fileInput = modal.get('input[type="file"]')
    const file = new File(['x'], 'neu.jpg', { type: 'image/jpeg' })
    Object.defineProperty(fileInput.element, 'files', { value: [file] })
    await fileInput.trigger('change')
    await flushPromises()

    const [call] = callsTo(fetchMock, 'POST', '/api/admin/events/2/images')
    expect((call![1]!.body as FormData).getAll('files')).toEqual([file])
    expect(modal.findAll('.images__item')).toHaveLength(2)
    wrapper.unmount()
  })

  it('deletes an event after confirming', async () => {
    const fetchMock = mockApi({ 'DELETE /api/admin/events/1': () => new Response(null, { status: 204 }) })
    const wrapper = await mountView()
    const modal = await openEdit(wrapper, 0)

    await button(modal as unknown as VueWrapper, 'Löschen').trigger('click')
    await button(modal as unknown as VueWrapper, 'Ja, löschen').trigger('click')
    await flushPromises()

    expect(callsTo(fetchMock, 'DELETE', '/api/admin/events/1')).toHaveLength(1)
    expect(modal.get('dialog').attributes('open')).toBeUndefined()
    wrapper.unmount()
  })

  it('gives the role User no delete buttons for events', async () => {
    loginWith(userPermissions)
    mockApi()
    const wrapper = await mountView()
    const modal = await openEdit(wrapper, 1)

    expect(modal.findAll('.base-modal__actions button').map((b) => b.text())).toEqual(['Abbrechen', 'Speichern'])
    // Photos may still be deleted (images.delete)
    expect(modal.getComponent(AdminImagesEditor).text()).toContain('Löschen')
    wrapper.unmount()
  })
})
