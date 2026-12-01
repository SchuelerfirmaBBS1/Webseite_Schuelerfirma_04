import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseSlider from '../BaseSlider.vue'

const images = [
  { src: '/a.jpg', alt: 'A' },
  { src: '/b.jpg', alt: 'B' },
  { src: '/c.jpg', alt: 'C' },
]

describe('BaseSlider', () => {
  // jsdom has no layout or scrolling: give the track a width and record scrollTo calls
  const scrollTo = vi.fn()

  beforeEach(() => {
    scrollTo.mockClear()
    Element.prototype.scrollTo = scrollTo
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(400)
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  function mountSlider(list = images) {
    return mount(BaseSlider, { props: { images: list, label: 'Anhänger' } })
  }

  it('renders one slide per image with its alt text and a labelled region', () => {
    const wrapper = mountSlider()
    expect(wrapper.attributes('aria-label')).toBe('Anhänger')
    expect(wrapper.findAll('img').map((img) => img.attributes('alt'))).toEqual(['A', 'B', 'C'])
    expect(wrapper.findAll('li')[1]?.attributes('aria-label')).toBe('2 von 3')
  })

  it('scrolls to the next image and announces it', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Nächstes Bild"]').trigger('click')
    expect(scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ left: 400 }))
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
  })

  it('wraps around from the first to the last image', async () => {
    const wrapper = mountSlider()
    await wrapper.get('[aria-label="Vorheriges Bild"]').trigger('click')
    expect(scrollTo).toHaveBeenLastCalledWith(expect.objectContaining({ left: 800 }))
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 3 von 3')
  })

  it('follows a manual swipe', async () => {
    const wrapper = mountSlider()
    const track = wrapper.get('ul')
    Object.defineProperty(track.element, 'scrollLeft', { value: 400, configurable: true })
    await track.trigger('scroll')
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
  })

  it('shows no arrows for a single image', () => {
    const wrapper = mountSlider([images[0]!])
    expect(wrapper.findAll('button')).toHaveLength(0)
  })
})
