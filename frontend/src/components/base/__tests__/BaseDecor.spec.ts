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

  it('draws the swirl as one line and salt as five filled grains', () => {
    expect(mount(BaseDecor).findAll('path.base-decor__stroke')).toHaveLength(1)
    expect(mount(BaseDecor, { props: { kind: 'salt' } }).findAll('path.base-decor__grain')).toHaveLength(5)
  })

  it('draws a single grain as one filled shape', () => {
    expect(mount(BaseDecor, { props: { kind: 'grain' } }).findAll('path.base-decor__grain')).toHaveLength(1)
  })

  it('spins only the swirl', () => {
    expect(mount(BaseDecor, { props: { spin: true } }).classes()).toContain('base-decor--spin')
    expect(mount(BaseDecor, { props: { kind: 'salt', spin: true } }).classes()).not.toContain('base-decor--spin')
  })
})
