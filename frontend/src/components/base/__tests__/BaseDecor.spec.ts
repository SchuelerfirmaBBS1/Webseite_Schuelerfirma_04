import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseDecor from '../BaseDecor.vue'

describe('BaseDecor', () => {
  it('uses md as the default size (no size class)', () => {
    const classes = mount(BaseDecor).classes()
    expect(classes).not.toContain('base-decor--sm')
    expect(classes).not.toContain('base-decor--lg')
  })

  it.each(['sm', 'lg'] as const)('adds the %s size class', (size) => {
    expect(mount(BaseDecor, { props: { size } }).classes()).toContain(`base-decor--${size}`)
  })

  it('draws dots as circles and stars as lines', () => {
    expect(mount(BaseDecor, { props: { kind: 'dots' } }).findAll('circle')).toHaveLength(6)
    expect(mount(BaseDecor, { props: { kind: 'star' } }).findAll('line')).toHaveLength(8)
  })
})
