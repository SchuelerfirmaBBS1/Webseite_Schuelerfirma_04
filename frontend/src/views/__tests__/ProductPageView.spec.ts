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

  it('shows a card per product with all its images in a slider, main image first', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const cards = wrapper.findAll('main > section')[0]!.findAll('article')

    expect(cards.map((card) => card.get('h3').text())).toEqual(['Schlüsselanhänger Lüneburg', 'Vase'])
    const slider = cards[0]!.get('[aria-roledescription="Karussell"]')
    expect(slider.attributes('aria-label')).toBe('Bilder: Schlüsselanhänger Lüneburg')
    expect(slider.findAll('img').map((img) => img.attributes('alt'))).toEqual([
      'Grauer Anhänger mit Herz',
      'Grüner Anhänger',
    ])
    // Without images: the card's icon area (Print: printer), no slider and no placeholder box
    expect(cards[1]!.find('[aria-roledescription="Karussell"]').exists()).toBe(false)
    expect(cards[1]!.find('.base-card__media--icon svg').classes()).toContain('lucide-printer')
  })

  it('shows the description and only a visible price', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const cards = wrapper.findAll('article')

    expect(cards[0]!.text()).toContain('Aus recyceltem Filament')
    expect(cards[0]!.text()).toMatch(/3,50\s€/)
    expect(cards[1]!.text()).not.toContain('€')
  })

  it('shows no fixed eyebrow or intro and says when a category has no products yet', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const sections = wrapper.findAll('main > section')

    expect(sections[0]!.find('.base-heading__eyebrow').exists()).toBe(false)
    expect(sections[0]!.find('.base-heading__lead').exists()).toBe(false)
    expect(sections[1]!.text()).toContain('Hier kommen bald Produkte dazu.')
    expect(sections[1]!.find('article').exists()).toBe(false)
  })

  it('collapses long categories behind a chevron that only names its action for screen readers', async () => {
    const many = Array.from({ length: 8 }, (_, i) => ({
      ...products[1]!,
      id: 10 + i,
      name: `Produkt ${i + 1}`,
    }))
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : many))
    const wrapper = mount(ProductPageView)
    await flushPromises()
    const print = wrapper.findAll('main > section')[0]!
    const toggle = print.get('[aria-expanded]')
    const list = print.get(`#${toggle.attributes('aria-controls')}`)

    // All cards stay in the DOM; CSS hides those beyond two rows while collapsed
    expect(list.findAll('article')).toHaveLength(8)
    expect(list.classes()).toContain('category__products--collapsed')
    expect(toggle.attributes()).toMatchObject({ 'aria-expanded': 'false', 'aria-label': 'Alle 8 Produkte zeigen' })

    await toggle.trigger('click')
    expect(list.classes()).not.toContain('category__products--collapsed')
    expect(toggle.attributes()).toMatchObject({ 'aria-expanded': 'true', 'aria-label': 'Weniger Produkte zeigen' })
  })

  it('needs no toggle for two products or fewer', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView)
    await flushPromises()

    expect(wrapper.find('[aria-expanded]').exists()).toBe(false)
  })

  it('offers a retry when the API is unreachable', async () => {
    mockApi(() => new Response(null, { status: 502 }))
    const wrapper = mount(ProductPageView)
    await flushPromises()

    expect(wrapper.find('[role="alert"]').text()).toContain('können gerade nicht geladen werden')
    expect(wrapper.find('button').text()).toBe('Erneut versuchen')
  })
})
