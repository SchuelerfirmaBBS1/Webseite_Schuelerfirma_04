import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { mount } from '@vue/test-utils'
import { nextTick } from 'vue'
import BaseLightbox from '../BaseLightbox.vue'

const images = [
  { src: '/a.jpg', alt: 'Erstes' },
  { src: '/b.jpg', alt: 'Zweites' },
  { src: '/c.jpg', alt: 'Drittes' },
]

beforeEach(() => {
  // jsdom has no showModal/close on <dialog>
  HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
    this.setAttribute('open', '')
  })
  HTMLDialogElement.prototype.close = vi.fn(function (this: HTMLDialogElement) {
    this.removeAttribute('open')
    this.dispatchEvent(new Event('close'))
  })
})

afterEach(() => {
  document.body.innerHTML = ''
})

function mountLightbox(start = 0) {
  return mount(BaseLightbox, {
    props: { images, title: 'Vase', start, open: true, 'onUpdate:open': () => {} },
    attachTo: document.body,
  })
}

describe('BaseLightbox', () => {
  it('opens at the start image with caption and counter', async () => {
    const wrapper = mountLightbox(1)
    await nextTick()
    expect(wrapper.get('dialog').attributes('open')).toBeDefined()
    expect(wrapper.get('img').attributes('alt')).toBe('Zweites')
    expect(wrapper.get('.base-lightbox__caption').text()).toContain('Vase')
    expect(wrapper.get('[aria-live]').text()).toBe('Bild 2 von 3')
  })

  it('browses with the buttons and arrow keys and wraps around', async () => {
    const wrapper = mountLightbox()
    await wrapper.get('.base-lightbox__prev').trigger('click')
    expect(wrapper.get('img').attributes('alt')).toBe('Drittes')
    await wrapper.get('dialog').trigger('keydown', { key: 'ArrowRight' })
    expect(wrapper.get('img').attributes('alt')).toBe('Erstes')
    await wrapper.get('.base-lightbox__next').trigger('click')
    expect(wrapper.get('img').attributes('alt')).toBe('Zweites')
  })

  it('closes with × and with a click on the dark area, not on the photo', async () => {
    const wrapper = mountLightbox()
    await wrapper.get('img').trigger('click')
    expect(wrapper.emitted('update:open')).toBeUndefined()
    await wrapper.get('.base-lightbox__stage').trigger('click')
    expect(wrapper.emitted('update:open')).toEqual([[false]])
    await wrapper.get('.base-lightbox__close').trigger('click')
    expect(wrapper.emitted('update:open')).toEqual([[false], [false]])
  })

  it('has no arrows and no counter for a single image', () => {
    const wrapper = mount(BaseLightbox, { props: { images: [images[0]!], title: 'Vase', open: true } })
    expect(wrapper.find('.base-lightbox__prev').exists()).toBe(false)
    expect(wrapper.find('[aria-live]').exists()).toBe(false)
  })

  it('shows the info below the photo and keeps the title out of the caption', async () => {
    const wrapper = mount(BaseLightbox, {
      props: { images, title: 'Messe', open: true, 'onUpdate:open': () => {} },
      slots: { info: '<p class="text">Ganzer Text</p>' },
      attachTo: document.body,
    })
    await nextTick()
    expect(wrapper.get('dialog').classes()).toContain('base-lightbox--info')
    expect(wrapper.get('.base-lightbox__info .text').text()).toBe('Ganzer Text')
    expect(wrapper.get('.base-lightbox__caption strong').classes()).toContain('sr-only')
    expect(wrapper.find('img').exists()).toBe(true)
  })

  it('shows only the info when there are no images', async () => {
    const wrapper = mount(BaseLightbox, {
      props: { images: [], title: 'Markt', open: true, 'onUpdate:open': () => {} },
      slots: { info: '<p class="text">Fotos folgen</p>' },
      attachTo: document.body,
    })
    await nextTick()
    expect(wrapper.get('dialog').classes()).toContain('base-lightbox--info-only')
    expect(wrapper.find('img').exists()).toBe(false)
    expect(wrapper.find('.base-lightbox__prev').exists()).toBe(false)
    const labelId = wrapper.get('dialog').attributes('aria-labelledby')
    expect(wrapper.get(`#${labelId}`).text()).toBe('Markt')
  })
})
