import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount, type VueWrapper } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import { useAuthStore } from '@/stores/auth'
import type { AdminCategory, AdminProduct, ProductImage } from '@/api/products'
import ProductsView from '../ProductsView.vue'
import ProductEditModal from '../ProductEditModal.vue'
import AdminImagesEditor from '@/components/admin/AdminImagesEditor.vue'

// jsdom has no showModal/close on <dialog>; the content is rendered either way
const dialogProto = HTMLDialogElement.prototype as Partial<HTMLDialogElement>

const categories: AdminCategory[] = [
  { categoryId: 1, name: 'Print', isVisible: true },
  { categoryId: 2, name: 'Bite', isVisible: false },
]

function image(overrides: Partial<ProductImage>): ProductImage {
  return {
    imageId: 10,
    fileName: 'anhaenger.jpg',
    description: 'Grauer Anhänger mit Herz',
    contentType: 'image/jpeg',
    length: 1000,
    sortOrder: 0,
    isPrimary: true,
    url: '/api/admin/products/1/images/10/file',
    ...overrides,
  }
}

function product(overrides: Partial<AdminProduct>): AdminProduct {
  return {
    productId: 1,
    categoryId: 1,
    categoryName: 'Print',
    name: 'Schlüsselanhänger Lüneburg',
    description: 'Aus recyceltem Filament',
    price: 3.5,
    isPriceVisible: false,
    isActive: true,
    images: [image({})],
    ...overrides,
  }
}

const products = [product({})]

const json = (body: unknown, status = 200) => Response.json(body, { status })

/** Answers by URL and method; `overrides` win over the default list answers. */
function mockApi(overrides: Record<string, () => Response> = {}) {
  const fetchMock = vi.fn(async (path: string, init?: RequestInit) => {
    const key = `${init?.method ?? 'GET'} ${path}`
    if (overrides[key]) return overrides[key]()
    if (key === 'GET /api/admin/categories') return json(categories)
    if (key === 'GET /api/admin/products') return json(products)
    return new Response(null, { status: 500 })
  })
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

const callsTo = (fetchMock: ReturnType<typeof mockApi>, method: string, path: string) =>
  fetchMock.mock.calls.filter((call) => call[0] === path && (call[1]?.method ?? 'GET') === method)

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
      { path: '/admin/produkte', name: 'admin-products', component: ProductsView },
    ],
  })
  await router.push('/admin/produkte')
  const wrapper = mount(ProductsView, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()
  return wrapper
}

beforeEach(() => {
  setActivePinia(createPinia())
  loginWith(['products.read', 'products.manage', 'products.toggle-price-visibility'])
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

describe('ProductsView', () => {
  it('shows one block per category with its products, hidden categories marked', async () => {
    mockApi()
    const wrapper = await mountView()
    const blocks = wrapper.findAll('section.category')

    expect(blocks.map((block) => block.get('h2').text())).toEqual(['Print', 'Bite'])
    expect(blocks[0]!.findAll('tbody tr')).toHaveLength(1)
    expect(blocks[0]!.text()).toContain('Schlüsselanhänger Lüneburg')
    expect(blocks[0]!.text()).toContain('3,50')
    expect(blocks[1]!.text()).toContain('Ausgeblendet')
    expect(blocks[1]!.text()).toContain('Noch keine Produkte in Bite.')
    wrapper.unmount()
  })

  it('switches the price on for the website', async () => {
    const fetchMock = mockApi({
      'PUT /api/admin/products/1/price-visibility': () => new Response(null, { status: 204 }),
    })
    const wrapper = await mountView()

    await wrapper.get('tbody input[type="checkbox"]').setValue(true)
    await flushPromises()

    const [call] = callsTo(fetchMock, 'PUT', '/api/admin/products/1/price-visibility')
    expect(JSON.parse(call![1]!.body as string)).toEqual({ isPriceVisible: true })
    expect((wrapper.get('tbody input[type="checkbox"]').element as HTMLInputElement).checked).toBe(true)
    wrapper.unmount()
  })

  it('lets the role User only switch prices, without edit buttons', async () => {
    loginWith(['products.read', 'products.toggle-price-visibility'])
    mockApi()
    const wrapper = await mountView()

    expect(wrapper.text()).not.toContain('Bearbeiten')
    expect(wrapper.text()).not.toContain('anlegen')
    expect(wrapper.find('tbody input[type="checkbox"]').exists()).toBe(true)
    wrapper.unmount()
  })

  it('creates a product in the chosen category and stays open for images', async () => {
    const created = product({ productId: 2, name: 'Vase', price: 12, isPriceVisible: true, images: [] })
    const fetchMock = mockApi({ 'POST /api/admin/products': () => json(created, 201) })
    const wrapper = await mountView()

    await wrapper.findAll('section.category')[0]!.findAll('button').find((b) => b.text().startsWith('Produkt anlegen'))!.trigger('click')
    const modal = wrapper.getComponent(ProductEditModal)
    const inputs = modal.findAll('input:not([type="checkbox"])')
    await inputs[0]!.setValue('Vase')
    await inputs[1]!.setValue('12,00')
    await modal.findAll('input[type="checkbox"]')[0]!.setValue(true)
    await modal.get('form').trigger('submit')
    await flushPromises()

    const [call] = callsTo(fetchMock, 'POST', '/api/admin/products')
    expect(JSON.parse(call![1]!.body as string)).toEqual({
      categoryId: 1,
      name: 'Vase',
      description: null,
      price: 12,
      isPriceVisible: true,
      isActive: true,
    })
    expect(modal.text()).toContain('Jetzt kannst du Bilder hochladen')
    expect(modal.findComponent(AdminImagesEditor).exists()).toBe(true)
    wrapper.unmount()
  })

  it('counts down the 150 characters and refuses an older, longer description', async () => {
    const longText = 'x'.repeat(160)
    const fetchMock = mockApi({
      'GET /api/admin/products': () => json([product({ description: longText })]),
    })
    const wrapper = await mountView()

    await wrapper.findAll('button').find((b) => b.text().startsWith('Bearbeiten'))!.trigger('click')
    const modal = wrapper.getComponent(ProductEditModal)
    const textarea = modal.get('textarea')
    expect(textarea.attributes('maxlength')).toBe('150')
    expect(modal.text()).toContain('höchstens 150 Zeichen (10 zu viel)')

    await modal.get('form').trigger('submit')
    await flushPromises()
    expect(modal.text()).toContain('Bitte kürze die Beschreibung auf höchstens 150 Zeichen.')
    expect(callsTo(fetchMock, 'PUT', '/api/admin/products/1')).toHaveLength(0)

    await textarea.setValue('Kurz.')
    expect(modal.text()).toContain('(noch 145)')
    wrapper.unmount()
  })

  it('refuses a price that is not a number without asking the backend', async () => {
    const fetchMock = mockApi()
    const wrapper = await mountView()

    await wrapper.findAll('button').find((b) => b.text().startsWith('Bearbeiten'))!.trigger('click')
    const modal = wrapper.getComponent(ProductEditModal)
    await modal.findAll('input:not([type="checkbox"])')[1]!.setValue('drei Euro')
    await modal.get('form').trigger('submit')
    await flushPromises()

    expect(modal.text()).toContain('Bitte einen Preis wie 3,50 eingeben')
    expect(callsTo(fetchMock, 'PUT', '/api/admin/products/1')).toHaveLength(0)
    wrapper.unmount()
  })

  it('uploads images as form data and lists them', async () => {
    const uploaded = image({ imageId: 11, sortOrder: 1, isPrimary: false, description: null })
    const fetchMock = mockApi({ 'POST /api/admin/products/1/images': () => json([uploaded], 201) })
    const wrapper = await mountView()

    await wrapper.findAll('button').find((b) => b.text().startsWith('Bearbeiten'))!.trigger('click')
    const editor = wrapper.getComponent(AdminImagesEditor)
    const fileInput = editor.get('input[type="file"]')
    const file = new File(['x'], 'neu.jpg', { type: 'image/jpeg' })
    Object.defineProperty(fileInput.element, 'files', { value: [file] })
    await fileInput.trigger('change')
    await flushPromises()

    const [call] = callsTo(fetchMock, 'POST', '/api/admin/products/1/images')
    const body = call![1]!.body as FormData
    expect(body).toBeInstanceOf(FormData)
    expect(body.getAll('files')).toEqual([file])
    expect(new Headers(call![1]!.headers).has('Content-Type')).toBe(false)
    expect(editor.findAll('.images__item')).toHaveLength(2)
    expect(editor.text()).toContain('1 Bild hochgeladen.')
    wrapper.unmount()
  })

  it('saves changed image descriptions with the product, not with a button of their own', async () => {
    const updatedImage = image({ description: 'Anhänger mit LG' })
    const fetchMock = mockApi({
      'PUT /api/admin/products/1': () => json(product({})),
      'PUT /api/admin/products/1/images/10': () => json(updatedImage),
    })
    const wrapper = await mountView()

    await wrapper.findAll('button').find((b) => b.text().startsWith('Bearbeiten'))!.trigger('click')
    const modal = wrapper.getComponent(ProductEditModal)
    const editor = modal.getComponent(AdminImagesEditor)
    expect(editor.text()).not.toContain('Beschreibung speichern')
    await editor.get('input:not([type="file"])').setValue('  Anhänger mit LG ')
    await modal.get('form').trigger('submit')
    await flushPromises()

    expect(callsTo(fetchMock, 'PUT', '/api/admin/products/1')).toHaveLength(1)
    const [call] = callsTo(fetchMock, 'PUT', '/api/admin/products/1/images/10')
    expect(JSON.parse(call![1]!.body as string)).toEqual({
      description: 'Anhänger mit LG',
      sortOrder: 0,
      isPrimary: true,
    })
    expect(modal.get('dialog').attributes('open')).toBeUndefined()
    wrapper.unmount()
  })

  it('keeps the modal open when a description fails, and forgets unsaved ones after Abbrechen', async () => {
    const fetchMock = mockApi({
      'PUT /api/admin/products/1': () => json(product({})),
      'PUT /api/admin/products/1/images/10': () =>
        json({ title: 'Ungültig', errors: { Description: ['Zu lang.'] } }, 400),
    })
    const wrapper = await mountView()
    const openModal = () => wrapper.findAll('button').find((b) => b.text().startsWith('Bearbeiten'))!.trigger('click')

    await openModal()
    const modal = wrapper.getComponent(ProductEditModal)
    await modal.get('.images input:not([type="file"])').setValue('Neu')
    await modal.get('form').trigger('submit')
    await flushPromises()
    expect(callsTo(fetchMock, 'PUT', '/api/admin/products/1/images/10')).toHaveLength(1)
    expect(modal.get('dialog').attributes('open')).toBeDefined()
    expect(modal.text()).toContain('nicht alle Bildbeschreibungen')
    expect(modal.text()).toContain('Zu lang.')

    await modal.findAll('button').find((b) => b.text() === 'Abbrechen')!.trigger('click')
    await openModal()
    await flushPromises()
    const field = modal.get('.images input:not([type="file"])').element as HTMLInputElement
    expect(field.value).toBe('Grauer Anhänger mit Herz')
    wrapper.unmount()
  })
})
