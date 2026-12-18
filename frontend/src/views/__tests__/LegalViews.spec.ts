import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import ImpressumView from '../ImpressumView.vue'
import DatenschutzView from '../DatenschutzView.vue'

describe('legal pages', () => {
  it.each([
    ['Impressum', ImpressumView],
    ['Datenschutz', DatenschutzView],
  ])('%s has exactly one h1 with its title and the school address', (title, view) => {
    const wrapper = mount(view)

    const headings = wrapper.findAll('h1')
    expect(headings).toHaveLength(1)
    expect(headings[0]!.text()).toBe(title)
    expect(wrapper.find('address').text()).toContain('Berufsbildende Schulen I Lüneburg')
  })

  it('names the student company and its class in the Impressum', () => {
    const text = mount(ImpressumView).text()

    expect(text).toContain('PRINT&BITE')
    expect(text).toContain('HA26B')
  })

  it('states that the privacy policy uses no tracking', () => {
    expect(mount(DatenschutzView).text()).toContain('kein Tracking')
  })
})
