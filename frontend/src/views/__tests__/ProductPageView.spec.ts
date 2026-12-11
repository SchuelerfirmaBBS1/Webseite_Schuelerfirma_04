import { afterEach, describe, expect, it, vi } from 'vitest'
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

  it('shows each product with its main image, description and only a visible price', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const cards = wrapper.findAll('li')

    expect(cards).toHaveLength(2)
    expect(cards[0]!.get('img').attributes('alt')).toBe('Grauer Anhänger mit Herz')
    expect(cards[0]!.text()).toContain('Aus recyceltem Filament')
    expect(cards[0]!.text()).toMatch(/3,50\s€/)
    expect(cards[1]!.text()).not.toContain('€')
  })

  it('offers a retry when the API is unreachable', async () => {
    mockApi(() => new Response(null, { status: 502 }))
    const wrapper = mount(ProductPageView)
    await flushPromises()

    expect(wrapper.find('[role="alert"]').text()).toContain('können gerade nicht geladen werden')
    expect(wrapper.find('button').text()).toBe('Erneut versuchen')
  })
})
