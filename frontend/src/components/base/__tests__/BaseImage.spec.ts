import { defineComponent, h } from 'vue'
import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import BaseImage from '../BaseImage.vue'

describe('BaseImage', () => {
  it('clips a blob photo with its own clipPath', () => {
    const wrapper = mount(BaseImage, { props: { src: '/a.jpg', alt: 'A', frame: 'blob' } })
    const clipPath = wrapper.find('clipPath')
    const id = clipPath.attributes('id')

    expect(id).toBeTruthy()
    expect(clipPath.attributes('clipPathUnits')).toBe('objectBoundingBox')
    expect(wrapper.find('img').attributes('style')).toContain(`#${id}`)
  })

  it('gives two blob photos on one page different clipPath ids', () => {
    // Both in one app, as on a real page: ids from useId() are unique per app
    const Page = defineComponent({
      render: () => [
        h(BaseImage, { src: '/a.jpg', alt: 'A', frame: 'blob' }),
        h(BaseImage, { src: '/b.jpg', alt: 'B', frame: 'blob', blobShape: 2 }),
      ],
    })
    const [first, second] = mount(Page).findAll('clipPath')

    expect(first?.attributes('id')).not.toBe(second?.attributes('id'))
    expect(first?.find('path').attributes('d')).not.toBe(second?.find('path').attributes('d'))
  })

  it('renders no clipPath for other frames', () => {
    const wrapper = mount(BaseImage, { props: { src: '/a.jpg', alt: 'A', frame: 'organic' } })
    expect(wrapper.find('clipPath').exists()).toBe(false)
    expect(wrapper.find('img').attributes('style')).toBeUndefined()
  })
})
