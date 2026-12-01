import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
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
})
