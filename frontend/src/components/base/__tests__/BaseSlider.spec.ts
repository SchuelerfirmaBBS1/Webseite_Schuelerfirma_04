import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseSlider from '../BaseSlider.vue'

const images = [
  { src: '/a.jpg', alt: 'A' },
  { src: '/b.jpg', alt: 'B' },
  { src: '/c.jpg', alt: 'C' },
]

const WIDTH = 400

describe('BaseSlider', () => {
  // jsdom has no layout or scrolling: fake a 400px wide track whose scroll position follows scrollTo
  let scrollLeft = 0
  const scrollTo = vi.fn((options: ScrollToOptions) => {
    scrollLeft = options.left ?? 0
  })

  beforeEach(() => {
    vi.useFakeTimers()
    scrollLeft = 0
    scrollTo.mockClear()
    Element.prototype.scrollTo = scrollTo as unknown as Element['scrollTo']
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(WIDTH)
    vi.spyOn(Element.prototype, 'scrollLeft', 'get').mockImplementation(() => scrollLeft)
  })

  afterEach(() => {
    vi.useRealTimers()
    vi.restoreAllMocks()
  })

  function mountSlider(list = images) {
    return mount(BaseSlider, { props: { images: list, label: 'Anhänger' } })
  }

  /** The track scrolled and came to rest (scrollend where supported, else the fallback timer) */
  async function settle(wrapper: ReturnType<typeof mountSlider>) {
    await wrapper.get('ul').trigger('scroll')
    await wrapper.get('ul').trigger('scrollend')
    vi.runAllTimers()
  }

  it('renders the real slides with alt text and hides the two loop copies', () => {
    const wrapper = mountSlider()
    expect(wrapper.attributes('aria-label')).toBe('Anhänger')
    const real = wrapper.findAll('li:not([aria-hidden])')
    expect(real.map((li) => li.get('img').attributes('alt'))).toEqual(['A', 'B', 'C'])
    expect(real[1]?.attributes('aria-label')).toBe('2 von 3')
    // copy of the last image first, copy of the first image last, both without alt text
    const all = wrapper.findAll('li')
    expect(all).toHaveLength(5)
    expect(all[0]?.attributes('aria-hidden')).toBe('true')
    expect(all[0]?.get('img').attributes()).toMatchObject({ src: '/c.jpg', alt: '' })
    expect(all[4]?.get('img').attributes()).toMatchObject({ src: '/a.jpg', alt: '' })
  })

  it('starts on the first real image, after the copy', () => {
    mountSlider()
    expect(scrollLeft).toBe(WIDTH)
  })

  it('scrolls to the next image and announces it', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Nächstes Bild"]').trigger('click')
    expect(scrollLeft).toBe(2 * WIDTH)
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
  })

  it('goes on from the last image to the first without jumping back through the others', async () => {
    const wrapper = mountSlider()
    const next = wrapper.get('[aria-label="Nächstes Bild"]')
    await next.trigger('click')
    await next.trigger('click')
    await next.trigger('click')
    // landed on the copy of the first image behind the last one ...
    expect(scrollLeft).toBe(4 * WIDTH)
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 1 von 3')
    // ... and once it rests, it swaps to the real first image without animation
    await settle(wrapper)
    expect(scrollLeft).toBe(WIDTH)
    expect(scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ behavior: 'auto' }))
  })

  it('goes back from the first image to the last the same way', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Vorheriges Bild"]').trigger('click')
    expect(scrollLeft).toBe(0)
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 3 von 3')
    await settle(wrapper)
    expect(scrollLeft).toBe(3 * WIDTH)
  })

  it('follows a manual swipe', async () => {
    const wrapper = mountSlider()
    scrollLeft = 2 * WIDTH
    await wrapper.get('ul').trigger('scroll')
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
  })

  it('reports the image in view, so text beside it can follow (arrows, loop and swipe)', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Vorheriges Bild"]').trigger('click')
    scrollLeft = 2 * WIDTH
    await wrapper.get('ul').trigger('scroll')
    expect(wrapper.emitted('change')).toEqual([[2], [1]])
  })

  it('shows no arrows and no copies for a single image', () => {
    const wrapper = mountSlider([images[0]!])
    expect(wrapper.findAll('button')).toHaveLength(0)
    expect(wrapper.findAll('li')).toHaveLength(1)
  })
})
