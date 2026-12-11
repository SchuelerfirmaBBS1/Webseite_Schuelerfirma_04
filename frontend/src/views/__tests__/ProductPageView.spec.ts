import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import type { PublicCategory, PublicProduct } from '@/api/catalog'
import ProductPageView from '../ProductPageView.vue'

const categories: PublicCategory[] = [
  { id: 2, name: 'Bite' },
  { id: 3, name: 'Handwerk' },
  { id: 4, name: 'Kerzen' },
  { id: 1, name: 'Print' },
]

const products: PublicProduct[] = [
  {
    id: 1,
    categoryId: 1,
    categoryName: 'Print',
    name: 'Schlüsselanhänger Lüneburg',
    description: 'Aus recyceltem Filament',
    price: 3.5,
    images: [
      { url: '/api/public/products/1/images/1/file', description: 'Grüner Anhänger', isPrimary: false },
      { url: '/api/public/products/1/images/2/file', description: 'Grauer Anhänger mit Herz', isPrimary: true },
    ],
  },
  { id: 2, categoryId: 1, categoryName: 'Print', name: 'Vase', description: null, price: null, images: [] },
]

function mockApi(answer: (path: string) => Response) {
  vi.stubGlobal('fetch', vi.fn(async (path: string) => answer(path)))
}

beforeEach(() => {
  // jsdom has no element scrolling; BaseSlider scrolls its track on mount
  Element.prototype.scrollTo = vi.fn() as unknown as Element['scrollTo']
})

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('ProductPageView', () => {
  it('shows Print, Bite and Handwerk first, then other categories', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()

    expect(wrapper.findAll('h2').map((h) => h.text())).toEqual(['Print', 'Bite', 'Handwerk', 'Kerzen'])
  })

  it('shows one slide per product with its main image, else a placeholder', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const print = wrapper.get('[aria-label="Produkte: Print"]')
    const slides = print.findAll('li:not([aria-hidden])')

    expect(slides).toHaveLength(2)
    expect(slides[0]!.get('img').attributes('alt')).toBe('Grauer Anhänger mit Herz')
    // Without images: BaseImage's placeholder, no broken img
    expect(slides[1]!.find('img').exists()).toBe(false)
  })

  it('shows the text of the product in view and only a visible price', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const texts = wrapper.findAll('article')

    expect(texts).toHaveLength(2)
    expect(texts[0]!.text()).toContain('Schlüsselanhänger Lüneburg')
    expect(texts[0]!.text()).toContain('Aus recyceltem Filament')
    expect(texts[0]!.text()).toMatch(/3,50\s€/)
    expect(texts[0]!.attributes('aria-hidden')).toBeUndefined()
    expect(texts[1]!.attributes('aria-hidden')).toBe('true')
    expect(texts[1]!.text()).not.toContain('€')

    // The slider reports the next product; its text becomes the visible one
    wrapper.findComponent({ name: 'BaseSlider' }).vm.$emit('change', 1)
    await flushPromises()
    expect(texts[0]!.attributes('aria-hidden')).toBe('true')
    expect(texts[1]!.attributes('aria-hidden')).toBeUndefined()
  })

  it('gives the main areas their intro and says when a category has no products yet', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const sections = wrapper.findAll('main > section')

    expect(sections[0]!.text()).toContain('3D-Druck')
    expect(sections[1]!.text()).toContain('Hier kommen bald Produkte dazu.')
    expect(sections[1]!.find('[aria-roledescription="Karussell"]').exists()).toBe(false)
  })

  it('offers a retry when the API is unreachable', async () => {
    mockApi(() => new Response(null, { status: 502 }))
    const wrapper = mount(ProductPageView)
    await flushPromises()

    expect(wrapper.find('[role="alert"]').text()).toContain('können gerade nicht geladen werden')
    expect(wrapper.find('button').text()).toBe('Erneut versuchen')
  })
})
