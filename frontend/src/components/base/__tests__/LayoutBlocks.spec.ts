import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import { Croissant } from '@lucide/vue'
import BaseCardGrid from '../BaseCardGrid.vue'
import BaseSectionHead from '../BaseSectionHead.vue'
import BaseCard from '../BaseCard.vue'

describe('BaseCardGrid', () => {
  it('renders the chosen element with its column class', () => {
    const wrapper = mount(BaseCardGrid, {
      props: { as: 'ul', columns: 3 },
      slots: { default: '<li>A</li><li>B</li>' },
    })
    const grid = wrapper.find('.base-card-grid__grid')
    expect(grid.element.tagName).toBe('UL')
    expect(grid.classes()).toContain('base-card-grid__grid--3')
    expect(grid.findAll('li')).toHaveLength(2)
  })

  it('uses auto columns by default', () => {
    expect(mount(BaseCardGrid).find('.base-card-grid__grid').classes()).toContain('base-card-grid__grid--auto')
  })
})

describe('BaseSectionHead', () => {
  it('renders heading and action, and no action wrapper without the slot', () => {
    const withAction = mount(BaseSectionHead, { slots: { default: '<h2>Termine</h2>', action: '<a href="/termine">Alle</a>' } })
    expect(withAction.find('h2').text()).toBe('Termine')
    expect(withAction.find('.base-section-head__action a').exists()).toBe(true)

    const without = mount(BaseSectionHead, { slots: { default: '<h2>Termine</h2>' } })
    expect(without.find('.base-section-head__action').exists()).toBe(false)
  })
})

describe('BaseCard icon', () => {
  it('shows the icon area when there is no media slot', () => {
    const wrapper = mount(BaseCard, { props: { title: 'Bite', icon: Croissant } })
    expect(wrapper.find('.base-card__media--icon').exists()).toBe(true)
  })

  it('prefers the media slot over the icon', () => {
    const wrapper = mount(BaseCard, {
      props: { title: 'Bite', icon: Croissant },
      slots: { media: '<img alt="" src="/a.jpg" />' },
    })
    expect(wrapper.find('.base-card__media--icon').exists()).toBe(false)
    expect(wrapper.find('img').exists()).toBe(true)
  })
})
