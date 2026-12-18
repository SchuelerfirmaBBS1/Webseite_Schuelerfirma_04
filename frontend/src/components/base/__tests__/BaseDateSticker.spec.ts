import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseDateSticker from '../BaseDateSticker.vue'

describe('BaseDateSticker', () => {
  it('shows day and short month as a cream sticker in a time element', () => {
    const wrapper = mount(BaseDateSticker, { props: { date: '2026-03-07' } })
    const time = wrapper.get('time')
    expect(time.attributes('datetime')).toBe('2026-03-07')
    expect(time.text()).toBe('7 Mär')
    expect(wrapper.find('.base-sticker--cream').exists()).toBe(true)
  })
})
