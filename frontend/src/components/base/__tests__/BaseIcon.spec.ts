import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import { Mail } from '@lucide/vue'
import BaseIcon from '../BaseIcon.vue'

describe('BaseIcon', () => {
  it('renders the Lucide icon at the default md size (20px) with a 2px line', () => {
    const svg = mount(BaseIcon, { props: { icon: Mail } }).get('svg')
    expect(svg.attributes('width')).toBe('20')
    expect(svg.attributes('height')).toBe('20')
    // absoluteStrokeWidth keeps the visible line at 2px: 2 * 24 / 20
    expect(Number(svg.attributes('stroke-width'))).toBeCloseTo(2.4)
    expect(svg.attributes('stroke')).toBe('currentColor')
  })

  it('maps the size names to fixed pixel sizes', () => {
    expect(mount(BaseIcon, { props: { icon: Mail, size: 'sm' } }).get('svg').attributes('width')).toBe('16')
    expect(mount(BaseIcon, { props: { icon: Mail, size: 'lg' } }).get('svg').attributes('width')).toBe('24')
  })

  it('scales the line with the xl icon (48px, 4px line) so it does not look thin', () => {
    const svg = mount(BaseIcon, { props: { icon: Mail, size: 'xl' } }).get('svg')
    expect(svg.attributes('width')).toBe('48')
    // Relative stroke in Lucide's 24px viewBox: 2 units = 4px at 48px
    expect(Number(svg.attributes('stroke-width'))).toBe(2)
  })

  it('is decorative and hidden from screen readers without a label', () => {
    const svg = mount(BaseIcon, { props: { icon: Mail } }).get('svg')
    expect(svg.attributes('aria-hidden')).toBe('true')
    expect(svg.attributes('role')).toBeUndefined()
  })

  it('is announced as an image when it has a label', () => {
    const svg = mount(BaseIcon, { props: { icon: Mail, label: 'E-Mail' } }).get('svg')
    expect(svg.attributes('role')).toBe('img')
    expect(svg.attributes('aria-label')).toBe('E-Mail')
    expect(svg.attributes('aria-hidden')).toBeUndefined()
  })
})
