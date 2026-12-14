import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import AboutView from '../AboutView.vue'

const Empty = defineComponent({ render: () => h('div') })

async function mountAbout() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/ueber-uns', component: AboutView },
      { path: '/termine', component: Empty },
      { path: '/kontakt', component: Empty },
    ],
  })
  await router.push('/ueber-uns')
  return mount(AboutView, { global: { plugins: [router] } })
}

describe('AboutView', () => {
  it('has one page heading', async () => {
    const wrapper = await mountAbout()
    const headings = wrapper.findAll('h1')
    expect(headings).toHaveLength(1)
    expect(headings[0]!.text()).toContain('Wir sind PRINT&BITE')
  })

  it('links the three areas to their sections on this page', async () => {
    const wrapper = await mountAbout()
    const hrefs = wrapper.findAll('a').map((link) => link.attributes('href'))
    expect(hrefs).toEqual(expect.arrayContaining(['#print', '#bite', '#handwerk']))
    expect(wrapper.find('section#print').exists()).toBe(true)
    expect(wrapper.find('section#bite').exists()).toBe(true)
    expect(wrapper.find('section#handwerk').exists()).toBe(true)
  })

  it('links the Recyclingfabrik in the Print section, in a new tab', async () => {
    const wrapper = await mountAbout()
    const link = wrapper.find('section#print a[href="https://www.recyclingfabrik.com/"]')
    expect(link.text()).toContain('Recyclingfabrik')
    expect(link.attributes('target')).toBe('_blank')
    expect(link.attributes('rel')).toBe('noopener noreferrer')
  })

  it('links the BBS II website in the Handwerk section, in a new tab', async () => {
    const wrapper = await mountAbout()
    const link = wrapper.find('section#handwerk a[href="https://www.georg-sonnin-schule.de/"]')
    expect(link.text()).toContain('Georg-Sonnin-Schule')
    expect(link.attributes('target')).toBe('_blank')
    expect(link.attributes('rel')).toBe('noopener noreferrer')
  })

  it('ends with links to the events and the contact page', async () => {
    const wrapper = await mountAbout()
    const hrefs = wrapper.findAll('a').map((link) => link.attributes('href'))
    expect(hrefs).toEqual(expect.arrayContaining(['/termine', '/kontakt']))
  })

  it('describes every photo', async () => {
    const wrapper = await mountAbout()
    for (const image of wrapper.findAll('img')) {
      expect(image.attributes('alt')).toBeTruthy()
    }
  })
})
