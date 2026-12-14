import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import CookieConsent from '../CookieConsent.vue'
import LocationMap from '../LocationMap.vue'
import AppFooter from '../AppFooter.vue'
import { useConsentStore } from '@/stores/consent'

const Empty = defineComponent({ render: () => h('div') })
const dialogProto = HTMLDialogElement.prototype as Partial<HTMLDialogElement>

/** The consent dialog together with the footer (cookie icon, map), as on a real page */
const Page = defineComponent({ render: () => [h(AppFooter), h(CookieConsent)] })

async function mountAt(path: string) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: ['/', '/datenschutz', '/impressum', '/admin/login'].map((p) => ({ path: p, component: Empty })),
  })
  await router.push(path)
  const wrapper = mount(Page, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()
  return { wrapper, router }
}

function dialogOpen(): boolean {
  return document.querySelector('dialog')?.hasAttribute('open') ?? false
}

function buttonByText(wrapper: ReturnType<typeof mount>, text: string) {
  const button = wrapper.findAll('button').find((b) => b.text() === text)
  if (!button) throw new Error(`No button "${text}"`)
  return button
}

describe('cookie consent', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    dialogProto.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '')
    })
    dialogProto.close = vi.fn(function (this: HTMLDialogElement) {
      this.removeAttribute('open')
    })
  })

  afterEach(() => {
    delete dialogProto.showModal
    delete dialogProto.close
    document.body.innerHTML = ''
  })

  it('asks on the first visit and loads no map until allowed', async () => {
    const { wrapper } = await mountAt('/')
    expect(dialogOpen()).toBe(true)
    expect(document.querySelector('dialog .lucide-cookie.cookie-consent__icon')).not.toBeNull()
    expect(document.querySelectorAll('dialog .base-modal__actions .cookie-consent__crumb')).toHaveLength(5)
    expect(wrapper.find('iframe').exists()).toBe(false)
    expect(wrapper.find('.location-map--blocked .lucide-map').exists()).toBe(true)
  })

  it('offers both choices with the same button style', async () => {
    const { wrapper } = await mountAt('/')
    const decline = buttonByText(wrapper, 'Nur notwendige Cookies')
    const accept = buttonByText(wrapper, 'Google Maps erlauben')
    expect(decline.classes()).toEqual(accept.classes())
  })

  it('keeps the map off after declining', async () => {
    const { wrapper } = await mountAt('/')
    await buttonByText(wrapper, 'Nur notwendige Cookies').trigger('click')
    await flushPromises()
    expect(dialogOpen()).toBe(false)
    expect(useConsentStore().decided).toBe(true)
    expect(wrapper.find('iframe').exists()).toBe(false)
  })

  it('loads the map after allowing', async () => {
    const { wrapper } = await mountAt('/')
    await buttonByText(wrapper, 'Google Maps erlauben').trigger('click')
    await flushPromises()
    expect(dialogOpen()).toBe(false)
    expect(wrapper.find('iframe').exists()).toBe(true)
  })

  it('opens the consent dialog from the map placeholder', async () => {
    useConsentStore().decide(false)
    const { wrapper } = await mountAt('/')
    expect(dialogOpen()).toBe(false)

    await buttonByText(wrapper, 'Cookies akzeptieren').trigger('click')
    await flushPromises()
    expect(dialogOpen()).toBe(true)
    expect(useConsentStore().googleMaps).toBe(false)

    await buttonByText(wrapper, 'Google Maps erlauben').trigger('click')
    await flushPromises()
    expect(wrapper.find('iframe').exists()).toBe(true)
  })

  it('reopens from the cookie icon in the footer, so the choice can be withdrawn', async () => {
    useConsentStore().decide(true)
    const { wrapper } = await mountAt('/')
    expect(dialogOpen()).toBe(false)

    await wrapper.find('button[aria-label="Cookie-Einstellungen"]').trigger('click')
    await flushPromises()
    expect(dialogOpen()).toBe(true)
    expect(wrapper.text()).toContain('Aktuelle Auswahl: Google Maps ist erlaubt.')

    await buttonByText(wrapper, 'Nur notwendige Cookies').trigger('click')
    await flushPromises()
    expect(wrapper.find('iframe').exists()).toBe(false)
  })

  it('closing with × decides nothing and does not ask again on this visit', async () => {
    const { wrapper, router } = await mountAt('/')
    await wrapper.find('button[aria-label="Schließen"]').trigger('click')
    await flushPromises()
    expect(dialogOpen()).toBe(false)
    expect(useConsentStore().decided).toBe(false)

    await router.push('/admin/login')
    await flushPromises()
    expect(dialogOpen()).toBe(false)
  })

  it('stays closed on the legal pages so they can be read first', async () => {
    await mountAt('/datenschutz')
    expect(dialogOpen()).toBe(false)
  })
})

describe('LocationMap', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
  })

  it('shows the placeholder without consent and the embed with it', async () => {
    const wrapper = mount(LocationMap)
    expect(wrapper.find('.location-map--blocked').exists()).toBe(true)
    expect(wrapper.find('iframe').exists()).toBe(false)

    useConsentStore().decide(true)
    await flushPromises()
    expect(wrapper.find('iframe').exists()).toBe(true)
  })
})
