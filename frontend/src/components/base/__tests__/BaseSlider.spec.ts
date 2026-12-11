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

  it('renders one slide per image with its alt text and position', () => {
    const wrapper = mountSlider()
    expect(wrapper.attributes('aria-label')).toBe('Anhänger')
    const slides = wrapper.findAll('li')
    expect(slides.map((li) => li.get('img').attributes('alt'))).toEqual(['A', 'B', 'C'])
    expect(slides[1]?.attributes('aria-label')).toBe('2 von 3')
  })

  it('scrolls to the next image and announces it', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Nächstes Bild"]').trigger('click')
    expect(scrollLeft).toBe(WIDTH)
    expect(scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ behavior: 'smooth' }))
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
  })

  it('greys out the arrow at each end and ignores clicks there, keeping it focusable', async () => {
    const wrapper = mountSlider()
    const prev = wrapper.get('[aria-label="Vorheriges Bild"]')
    const next = wrapper.get('[aria-label="Nächstes Bild"]')
    expect(prev.attributes('aria-disabled')).toBe('true')
    expect(next.attributes('aria-disabled')).toBe('false')

    await prev.trigger('click')
    expect(scrollTo).not.toHaveBeenCalled()

    await next.trigger('click')
    await settle(wrapper)
    await next.trigger('click')
    await settle(wrapper)
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 3 von 3')
    expect(next.attributes('aria-disabled')).toBe('true')
    expect(next.attributes('disabled')).toBeUndefined()

    scrollTo.mockClear()
    await next.trigger('click')
    expect(scrollTo).not.toHaveBeenCalled()
    expect(prev.attributes('aria-disabled')).toBe('false')
  })

  it('follows a manual swipe', async () => {
    const wrapper = mountSlider()
    scrollLeft = 2 * WIDTH
    await wrapper.get('ul').trigger('scroll')
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 3 von 3')
  })

  it('keeps the new image while the arrow animation is still near the old one (no flicker back)', async () => {
    const wrapper = mountSlider()
    // Smooth scrolling: scrollTo only starts the animation, the track is still on the first image
    scrollTo.mockImplementationOnce(() => {})
    await wrapper.get('[aria-label="Nächstes Bild"]').trigger('click')
    scrollLeft = 0.3 * WIDTH
    await wrapper.get('ul').trigger('scroll')
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
    expect(wrapper.emitted('change')).toEqual([[1]])
    // the animation arrives; after it rests, swipes are followed again
    scrollLeft = WIDTH
    await settle(wrapper)
    scrollLeft = 2 * WIDTH
    await wrapper.get('ul').trigger('scroll')
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 3 von 3')
  })

  it('reports the image in view, so text beside it can follow (arrows and swipe)', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Nächstes Bild"]').trigger('click')
    await settle(wrapper)
    scrollLeft = 2 * WIDTH
    await wrapper.get('ul').trigger('scroll')
    expect(wrapper.emitted('change')).toEqual([[1], [2]])
  })

  it('makes every image a button that asks to enlarge it, when zoomable', async () => {
    const wrapper = mount(BaseSlider, { props: { images, label: 'Anhänger', zoomable: true } })
    const buttons = wrapper.findAll('li button')
    expect(buttons.map((b) => b.attributes('aria-label'))).toEqual([
      'Bild vergrößern: A',
      'Bild vergrößern: B',
      'Bild vergrößern: C',
    ])
    // The button names the image; the image inside would only repeat it
    expect(buttons[0]!.get('img').attributes('alt')).toBe('')
    await buttons[1]!.trigger('click')
    expect(wrapper.emitted('open')).toEqual([[1]])
  })

  it('starts at the given image', () => {
    const wrapper = mount(BaseSlider, { props: { images, label: 'Anhänger', start: 2 } })
    expect(scrollLeft).toBe(2 * WIDTH)
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 3 von 3')
    expect(wrapper.get('[aria-label="Nächstes Bild"]').attributes('aria-disabled')).toBe('true')
  })

  it('puts the arrows beside the image when asked, not with a single image', () => {
    const outside = mount(BaseSlider, { props: { images, label: 'Anhänger', arrows: 'outside' } })
    expect(outside.classes()).toContain('base-slider--arrows-outside')
    expect(mountSlider().classes()).not.toContain('base-slider--arrows-outside')
    const single = mount(BaseSlider, { props: { images: [images[0]!], label: 'Anhänger', arrows: 'outside' } })
    expect(single.classes()).not.toContain('base-slider--arrows-outside')
  })

  it('shows no arrows for a single image', () => {
    const wrapper = mountSlider([images[0]!])
    expect(wrapper.findAll('button')).toHaveLength(0)
    expect(wrapper.findAll('li')).toHaveLength(1)
  })
})
