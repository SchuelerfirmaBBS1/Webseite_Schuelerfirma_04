import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseFrame from '../BaseFrame.vue'

describe('BaseFrame', () => {
  it('defaults to a blue plate, tilted left, without label', () => {
    const wrapper = mount(BaseFrame, { props: { src: '/a.png', alt: 'Anhänger' } })
    const classes = wrapper.get('figure').classes()
    expect(classes).toContain('base-frame--plate-blue')
    // Left is the default tilt in CSS, so only "right" needs a modifier class
    expect(classes).not.toContain('base-frame--tilt-right')
    expect(wrapper.find('figcaption').exists()).toBe(false)
  })

  it('renders the image with its alt text', () => {
    const wrapper = mount(BaseFrame, { props: { src: '/a.png', alt: 'Anhänger' } })
    expect(wrapper.get('img').attributes()).toMatchObject({ src: '/a.png', alt: 'Anhänger' })
  })

  it('hides the plate from assistive technology', () => {
    const wrapper = mount(BaseFrame, { props: { src: '/a.png', alt: '' } })
    expect(wrapper.get('.base-frame__plate').attributes('aria-hidden')).toBe('true')
  })

  it('shows a labelled white placeholder instead of a photo without src', () => {
    const wrapper = mount(BaseFrame, { props: { alt: 'Pizzaschnecken' } })
    expect(wrapper.find('img').exists()).toBe(false)
    expect(wrapper.get('.base-frame__img').attributes()).toMatchObject({
      role: 'img',
      'aria-label': 'Pizzaschnecken',
    })
  })

  it('puts the label on the corner by default and raises it on request', () => {
    const corner = mount(BaseFrame, { props: { src: '/a.png', alt: '', label: 'Print' } })
    expect(corner.get('figcaption').classes()).not.toContain('base-frame__label--raised')

    const raised = mount(BaseFrame, {
      props: { src: '/a.png', alt: '', label: 'Print', labelPosition: 'raised' },
    })
    expect(raised.get('figcaption').classes()).toContain('base-frame__label--raised')
  })

  it('applies plate, tilt and label options', () => {
    const wrapper = mount(BaseFrame, {
      props: { src: '/a.png', alt: '', plate: 'ink', tilt: 'right', label: 'Bite', labelTone: 'terracotta' },
    })
    expect(wrapper.get('figure').classes()).toEqual(
      expect.arrayContaining(['base-frame--plate-ink', 'base-frame--tilt-right']),
    )
    const label = wrapper.get('figcaption')
    expect(label.text()).toBe('Bite')
    // The label is a BaseSticker in the chosen tone
    expect(label.get('.base-sticker').classes()).toContain('base-sticker--terracotta')
  })
})
