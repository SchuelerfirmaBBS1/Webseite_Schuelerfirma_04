import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import type { PublicCategory, PublicProduct } from '@/api/catalog'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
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

const Empty = defineComponent({ render: () => h('div') })

/** The hero links to other pages, so the page needs a router */
const router = createRouter({
  history: createMemoryHistory(),
  routes: [
    { path: '/', component: Empty },
    { path: '/ueber-uns', component: Empty },
    { path: '/termine', component: Empty },
  ],
})

function mockApi(answer: (path: string) => Response) {
  vi.stubGlobal('fetch', vi.fn(async (path: string) => answer(path)))
}

beforeEach(() => {
  // jsdom has no element scrolling; BaseSlider scrolls its track on mount
  Element.prototype.scrollTo = vi.fn() as unknown as Element['scrollTo']
  // jsdom has no showModal/close on <dialog>
  HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
    this.setAttribute('open', '')
  })
  HTMLDialogElement.prototype.close = vi.fn(function (this: HTMLDialogElement) {
    this.removeAttribute('open')
  })
})

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('ProductPageView', () => {
  it('shows Print, Bite and Handwerk first, then other categories', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()

    expect(wrapper.findAll('.base-heading h2').map((h) => h.text())).toEqual(['Print', 'Bite', 'Handwerk', 'Kerzen'])
  })

  it('shows an index of all categories above each category, marking the current one', async () => {
    const withSpecial: PublicCategory[] = [...categories, { id: 9, name: 'Kooperation & Hände' }]
    mockApi((path) => Response.json(path.endsWith('categories') ? withSpecial : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()

    const sections = wrapper.findAll('main > section')
    expect(sections.map((section) => section.attributes('id'))).toEqual([
      'print',
      'bite',
      'handwerk',
      'kerzen',
      'kooperation-haende',
    ])
    // In the Bite section: Bite is the current entry, the others link to their sections
    const index = sections[1]!.get('nav')
    expect(index.findAll('li').map((li) => li.text())).toEqual(['Print', 'Bite', 'Handwerk', 'Kerzen', 'Kooperation & Hände'])
    expect(index.get('[aria-current="location"]').text()).toBe('Bite')
    expect(index.findAll('a').map((link) => link.attributes('href'))).toEqual([
      '#print',
      '#handwerk',
      '#kerzen',
      '#kooperation-haende',
    ])
  })

  it('shows no index for a single category', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? [{ id: 1, name: 'Print' }] : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    expect(wrapper.find('main > section nav').exists()).toBe(false)
  })

  it('decorates every second category, cycling through the decoration sets', async () => {
    const many: PublicCategory[] = Array.from({ length: 10 }, (_, i) => ({ id: 10 + i, name: `Kategorie ${i}` }))
    mockApi((path) => Response.json(path.endsWith('categories') ? many : []))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()

    const sections = wrapper.findAll('main > section')
    const decor = (i: number) =>
      sections[i]!.findAll('.decor svg').map((d) => d.classes().find((c) => c.startsWith('decor__')))
    // The 1st, 3rd, 5th ... stay plain
    expect([0, 2, 4, 6, 8].map((i) => sections[i]!.find('.decor').exists())).toEqual([false, false, false, false, false])
    expect([0, 2, 4, 6, 8].map((i) => sections[i]!.find('.margin-decor').exists())).toEqual([false, false, false, false, false])
    expect(decor(1)).toEqual(['decor__swirl'])
    expect(decor(3)).toEqual(['decor__grain', 'decor__salt'])
    // Salt set: one colour, plus the wide-screen cluster and two grains by the heading (the corner
    // grains need products)
    expect(sections[3]!.findAll('svg.base-decor').every((d) => d.classes('base-decor--terracotta'))).toBe(true)
    expect(sections[3]!.findAll('.margin-decor')).toHaveLength(3)
    expect(decor(5)).toEqual(['decor__swirl', 'decor__salt', 'decor__grain'])
    // Crumbs set: the salt set mirrored, the cluster now right of the content edge
    expect(decor(7)).toEqual(['decor__grain', 'decor__salt'])
    const crumbs = sections[7]!.findAll('.margin-decor')
    expect(crumbs).toHaveLength(3)
    expect(crumbs[0]!.attributes('style')).toContain('calc(100% - var(--container-padding) + 3.4rem)')
    // Then from the start
    expect(decor(9)).toEqual(['decor__swirl'])
  })

  it('shows a card per product with all its images in a slider, main image first', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    const cards = wrapper.findAll('main > section')[0]!.findAll('article')

    expect(cards.map((card) => card.get('h3').text())).toEqual(['Schlüsselanhänger Lüneburg', 'Vase'])
    const slider = cards[0]!.get('[aria-roledescription="Karussell"]')
    expect(slider.attributes('aria-label')).toBe('Bilder: Schlüsselanhänger Lüneburg')
    // Each image is a button named by the image description
    expect(slider.findAll('.base-slider__zoom').map((b) => b.attributes('aria-label'))).toEqual([
      'Bild vergrößern: Grauer Anhänger mit Herz',
      'Bild vergrößern: Grüner Anhänger',
    ])
    // Without images: the card's icon area (Print: printer), no slider and no placeholder box
    expect(cards[1]!.find('[aria-roledescription="Karussell"]').exists()).toBe(false)
    expect(cards[1]!.find('.base-card__media--icon svg').classes()).toContain('lucide-printer')
  })

  it('shows the description and only a visible price', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    const cards = wrapper.findAll('article')

    expect(cards[0]!.text()).toContain('Aus recyceltem Filament')
    expect(cards[0]!.text()).toMatch(/3,50\s€/)
    expect(cards[1]!.text()).not.toContain('€')
  })

  it('shows no fixed eyebrow or intro and says when a category has no products yet', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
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
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    const print = wrapper.findAll('main > section')[0]!
    const toggle = print.get('[aria-expanded]')
    const list = print.get(`#${toggle.attributes('aria-controls')}`)

    // All cards stay in the DOM; CSS hides those beyond the first row while collapsed
    expect(list.findAll('article')).toHaveLength(8)
    expect(list.classes()).toContain('category__products--collapsed')
    expect(toggle.attributes()).toMatchObject({ 'aria-expanded': 'false', 'aria-label': 'Alle 8 Produkte zeigen' })
    // More than three: the toggle is needed on wide grids too
    expect(toggle.element.parentElement!.classList.contains('category__toggle--narrow-only')).toBe(false)

    await toggle.trigger('click')
    expect(list.classes()).not.toContain('category__products--collapsed')
    expect(toggle.attributes()).toMatchObject({ 'aria-expanded': 'true', 'aria-label': 'Weniger Produkte zeigen' })
  })

  it('needs the toggle only on narrow grids for two or three products, and none for one', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    // Print has two products: they fit in the first row of three, but not in one column
    const toggle = wrapper.findAll('main > section')[0]!.get('[aria-expanded]')
    expect(toggle.element.parentElement!.classList.contains('category__toggle--narrow-only')).toBe(true)

    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products.slice(0, 1)))
    const single = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    expect(single.find('[aria-expanded]').exists()).toBe(false)
  })

  it('enlarges the clicked image in a lightbox with only that product\'s images', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] }, attachTo: document.body })
    await flushPromises()
    const print = wrapper.findAll('main > section')[0]!
    const lightbox = print.get('dialog.base-lightbox')
    expect(lightbox.attributes('open')).toBeUndefined()

    await print.get('article [aria-label="Bild vergrößern: Grüner Anhänger"]').trigger('click')
    await flushPromises()

    expect(lightbox.attributes('open')).toBeDefined()
    expect(lightbox.get('.base-lightbox__caption strong').text()).toBe('Schlüsselanhänger Lüneburg')
    // Starts at the clicked (second) image: main image first, then the others
    expect(lightbox.get('img').attributes('alt')).toBe('Grüner Anhänger')
    expect(lightbox.get('[aria-live]').text()).toBe('Bild 2 von 2')
    wrapper.unmount()
  })

  it('enlarges the image in view when the card is clicked anywhere, but not cards without images', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] }, attachTo: document.body })
    await flushPromises()
    const print = wrapper.findAll('main > section')[0]!
    const dialog = print.get('dialog.base-lightbox')
    const [withImages, withoutImages] = print.findAll('article')

    await withoutImages!.get('h3').trigger('click')
    await flushPromises()
    expect(dialog.attributes('open')).toBeUndefined()

    await withImages!.get('.product__description').trigger('click')
    await flushPromises()
    expect(dialog.attributes('open')).toBeDefined()
    expect(dialog.get('.base-lightbox__caption strong').text()).toBe('Schlüsselanhänger Lüneburg')
    // The slider showed its first (main) image
    expect(dialog.get('[aria-live]').text()).toBe('Bild 1 von 2')
    wrapper.unmount()
  })

  it('links to the about page and the events below the intro', async () => {
    mockApi((path) => Response.json(path.endsWith('categories') ? categories : products))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()
    const links = wrapper.findAll('.hero__actions a')
    expect(links.map((link) => [link.text(), link.attributes('href')])).toEqual([
      ['Über die Schülerfirma', '/ueber-uns'],
      ['Produkte direkt am Stand kaufen', '/termine'],
    ])
  })

  it('offers a retry when the API is unreachable', async () => {
    mockApi(() => new Response(null, { status: 502 }))
    const wrapper = mount(ProductPageView, { global: { plugins: [router] } })
    await flushPromises()

    expect(wrapper.find('[role="alert"]').text()).toContain('können gerade nicht geladen werden')
    expect(wrapper.find('button').text()).toBe('Erneut versuchen')
  })
})
