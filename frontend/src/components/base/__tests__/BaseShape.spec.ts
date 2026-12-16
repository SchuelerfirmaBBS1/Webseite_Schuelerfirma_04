import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseShape from '../BaseShape.vue'

describe('BaseShape', () => {
  it('is a decorative solid white shape by default', () => {
    const shape = mount(BaseShape).get('.base-shape')
    expect(shape.attributes('aria-hidden')).toBe('true')
    expect(shape.classes()).toEqual(['base-shape'])
  })

  it('sets variant and colour classes', () => {
    const shape = mount(BaseShape, { props: { variant: 'outline', color: 'cream' } }).get('.base-shape')
    expect(shape.classes()).toEqual(expect.arrayContaining(['base-shape--outline', 'base-shape--cream']))
    const circle = mount(BaseShape, { props: { variant: 'circle', color: 'blue' } }).get('.base-shape')
    expect(circle.classes()).toEqual(expect.arrayContaining(['base-shape--circle', 'base-shape--blue']))
  })
})
