import { afterEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h, nextTick } from 'vue'
import { mount } from '@vue/test-utils'
import BaseCurlArrow from '../BaseCurlArrow.vue'
import { curlArrowPath } from '../curlArrow'

/** y values of the line part of a path (before the arrowhead strokes) */
function lineYs(d: string) {
  const line = d.split(' M ')[0]!.replace(/^M /, '')
  return line.split(' L ').map((pair) => Number(pair.split(' ')[1]))
}

function stubMatchMedia(matches: Record<string, boolean>) {
  vi.stubGlobal('matchMedia', (query: string) => ({ matches: matches[query] ?? false }))
}

describe('curlArrowPath', () => {
  it('is a straight horizontal line when fully unrolled', () => {
    const ys = lineYs(curlArrowPath(1))
    expect(Math.max(...ys) - Math.min(...ys)).toBeLessThan(0.01)
  })

  it('is rolled up into a curl at rest', () => {
    const ys = lineYs(curlArrowPath(0))
    expect(Math.max(...ys) - Math.min(...ys)).toBeGreaterThan(5)
  })
})

describe('BaseCurlArrow', () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  const Button = defineComponent({
    render: () => h('button', ['Weiter', h(BaseCurlArrow)]),
  })

  it('is decorative', () => {
    stubMatchMedia({ '(hover: hover)': true })
    expect(mount(BaseCurlArrow).attributes('aria-hidden')).toBe('true')
  })

  it('unrolls while the surrounding button is hovered and rolls back up afterwards', async () => {
    // Reduced motion makes the change instant, so the test needs no animation frames
    stubMatchMedia({ '(hover: hover)': true, '(prefers-reduced-motion: reduce)': true })
    const wrapper = mount(Button, { attachTo: document.body })
    const rest = wrapper.get('path').attributes('d')

    await wrapper.get('button').trigger('mouseenter')
    await nextTick()
    expect(wrapper.get('path').attributes('d')).toBe(curlArrowPath(1))

    await wrapper.get('button').trigger('mouseleave')
    await nextTick()
    expect(wrapper.get('path').attributes('d')).toBe(rest)
    wrapper.unmount()
  })
})
