import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import { Users } from '@lucide/vue'
import BaseCard from '../BaseCard.vue'

describe('BaseCard', () => {
  it('renders a plain title without a link by default', () => {
    const wrapper = mount(BaseCard, { props: { title: 'Print' } })
    expect(wrapper.find('a').exists()).toBe(false)
    expect(wrapper.find('h3').text()).toBe('Print')
    expect(wrapper.classes()).not.toContain('base-card--link')
  })

  it('turns the title into the one link of the card with href', () => {
    const wrapper = mount(BaseCard, { props: { title: 'Print', href: '#print' } })
    const links = wrapper.findAll('a')
    expect(links).toHaveLength(1)
    expect(links[0]?.attributes('href')).toBe('#print')
    expect(links[0]?.text()).toBe('Print')
    expect(wrapper.classes()).toEqual(expect.arrayContaining(['base-card--link', 'base-card--interactive']))
  })

  it('shows the icon in the photo-sized area by default and small above the title when compact', () => {
    const large = mount(BaseCard, { props: { title: 'Benutzer', icon: Users } })
    expect(large.find('.base-card__media--icon').exists()).toBe(true)
    expect(large.find('.base-card__badge').exists()).toBe(false)

    const compact = mount(BaseCard, { props: { title: 'Benutzer', icon: Users, compact: true } })
    expect(compact.find('.base-card__media').exists()).toBe(false)
    expect(compact.find('.base-card__body .base-card__badge').exists()).toBe(true)
  })
})
