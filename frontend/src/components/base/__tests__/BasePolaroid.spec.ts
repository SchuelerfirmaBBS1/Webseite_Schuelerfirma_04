import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BasePolaroid from '../BasePolaroid.vue'

describe('BasePolaroid', () => {
  it('shows one card for one photo, and at most one sheet behind for more', () => {
    const sheets = (photoCount: number) =>
      mount(BasePolaroid, { props: { title: 'Messe', photoCount } }).findAll('.base-polaroid__sheet').length
    expect(sheets(1)).toBe(0)
    expect(sheets(2)).toBe(1)
    expect(sheets(12)).toBe(1)
  })

  it('shows the photo, or an icon area without one', () => {
    const withPhoto = mount(BasePolaroid, { props: { title: 'Messe', src: '/a.jpg', alt: 'Stand' } })
    expect(withPhoto.get('img').attributes('alt')).toBe('Stand')
    const without = mount(BasePolaroid, { props: { title: 'Messe' } })
    expect(without.find('img').exists()).toBe(false)
    expect(without.find('.base-icon-badge').exists()).toBe(true)
  })

  it('is one button with openLabel and emits open', async () => {
    const plain = mount(BasePolaroid, { props: { title: 'Messe' } })
    expect(plain.find('button').exists()).toBe(false)

    const wrapper = mount(BasePolaroid, { props: { title: 'Messe', openLabel: '3 Fotos von Messe ansehen' } })
    const button = wrapper.get('button')
    expect(button.attributes('aria-label')).toBe('3 Fotos von Messe ansehen')
    await button.trigger('click')
    expect(wrapper.emitted('open')).toHaveLength(1)
  })

  it('shows the date as a cream sticker and the title at the given level', () => {
    const wrapper = mount(BasePolaroid, { props: { title: 'Messe', level: 2, date: '2026-12-07' } })
    expect(wrapper.get('h2').text()).toBe('Messe')
    const time = wrapper.get('time')
    expect(time.attributes('datetime')).toBe('2026-12-07')
    expect(time.text()).toBe('7 Dez')
    expect(time.find('.base-sticker--cream').exists()).toBe(true)
  })

  it('shows a description only when given', () => {
    expect(mount(BasePolaroid, { props: { title: 'Messe' } }).find('.base-polaroid__description').exists()).toBe(false)
    const wrapper = mount(BasePolaroid, { props: { title: 'Messe', description: 'Zwei Tage Messe' } })
    expect(wrapper.get('.base-polaroid__description').text()).toBe('Zwei Tage Messe')
  })

  it('links the whole card with to, and greys out the empty frame with muted', () => {
    const wrapper = mount(BasePolaroid, {
      props: { title: 'Alle Termine entdecken', to: '/termine', muted: true },
      global: { stubs: { RouterLink: { props: ['to'], template: '<a :href="to"><slot /></a>' } } },
    })
    expect(wrapper.get('h3 a').attributes('href')).toBe('/termine')
    expect(wrapper.find('button').exists()).toBe(false)
    expect(wrapper.find('.base-polaroid__photo--muted').exists()).toBe(true)
    expect(wrapper.find('.base-icon-badge').exists()).toBe(false)
  })
})
