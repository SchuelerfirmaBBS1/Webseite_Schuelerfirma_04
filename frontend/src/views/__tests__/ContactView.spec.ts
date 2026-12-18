import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h } from 'vue'
import ContactView from '../ContactView.vue'
import * as contactApi from '@/api/contact'
import { useConsentStore } from '@/stores/consent'

const Empty = defineComponent({ render: () => h('div') })

async function mountContact() {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/kontakt', component: ContactView },
      { path: '/datenschutz', component: Empty },
    ],
  })
  await router.push('/kontakt')
  return mount(ContactView, { global: { plugins: [router] }, attachTo: document.body })
}

type Wrapper = Awaited<ReturnType<typeof mountContact>>

async function fillIn(wrapper: Wrapper) {
  const inputs = wrapper.findAll('.contact-form input:not([name="website"]):not([type="checkbox"])')
  const values = ['Erika', 'Muster', 'erika@example.org', 'Frage zum Stand']
  for (const [index, value] of values.entries()) {
    await inputs[index]!.setValue(value)
  }
  await wrapper.find('textarea').setValue('  Hallo, habt ihr im März einen Stand?  ')
  await wrapper.find('.contact-form input[type="checkbox"]').setValue(true)
}

function errorTexts(wrapper: Wrapper): string[] {
  return wrapper.findAll('.base-field__error').map((error) => error.text())
}

describe('ContactView', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
  })

  afterEach(() => {
    vi.restoreAllMocks()
    document.body.innerHTML = ''
  })

  it('has one page heading, the address and a link to the privacy policy', async () => {
    const wrapper = await mountContact()
    expect(wrapper.findAll('h1')).toHaveLength(1)
    expect(wrapper.text()).toContain('Spillbrunnenweg 1')
    expect(wrapper.find('a[href="/datenschutz"]').exists()).toBe(true)
  })

  it('shows the map once Google Maps is allowed, linking to Google Maps in a new tab', async () => {
    useConsentStore().decide(true)
    const wrapper = await mountContact()
    const map = wrapper.find('a.location-map')
    expect(map.attributes('aria-label')).toBe('BBS I Lüneburg auf Google Maps öffnen')
    expect(map.attributes('target')).toBe('_blank')
    expect(map.find('iframe').attributes('tabindex')).toBe('-1')
  })

  it('hides the honeypot field from people', async () => {
    const wrapper = await mountContact()
    const trap = wrapper.find('input[name="website"]')
    expect(trap.attributes('tabindex')).toBe('-1')
    expect(trap.attributes('autocomplete')).toBe('off')
    expect(trap.element.closest('[aria-hidden="true"]')).not.toBeNull()
  })

  it('checks required fields and the e-mail before sending, and focuses the first error', async () => {
    const send = vi.spyOn(contactApi, 'sendContactRequest')
    const wrapper = await mountContact()

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(send).not.toHaveBeenCalled()
    expect(errorTexts(wrapper)).toHaveLength(5)
    expect(document.activeElement).toBe(wrapper.find('.contact-form input').element)

    await fillIn(wrapper)
    await wrapper.findAll('.contact-form input')[2]!.setValue('erika@')
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(errorTexts(wrapper)).toEqual([expect.stringContaining('gültige E-Mail-Adresse')])
  })

  it('sends only after the privacy consent is checked', async () => {
    const send = vi.spyOn(contactApi, 'sendContactRequest').mockResolvedValue({ ok: true })
    const wrapper = await mountContact()
    await fillIn(wrapper)
    const consent = wrapper.find('.contact-form input[type="checkbox"]')
    await consent.setValue(false)

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(send).not.toHaveBeenCalled()
    expect(wrapper.find('.base-checkbox__error').text()).toBe('Bitte stimme der Speicherung deiner Angaben zu.')
    expect(document.activeElement).toBe(consent.element)

    await consent.setValue(true)
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(send).toHaveBeenCalledTimes(1)

    await wrapper.find('.contact__sent button').trigger('click')
    expect((wrapper.find('.contact-form input[type="checkbox"]').element as HTMLInputElement).checked).toBe(false)
    expect(wrapper.find('.base-checkbox__error').exists()).toBe(false)
  })

  it('sends the trimmed form and thanks the visitor', async () => {
    const send = vi.spyOn(contactApi, 'sendContactRequest').mockResolvedValue({ ok: true })
    const wrapper = await mountContact()

    await fillIn(wrapper)
    await wrapper.find('form').trigger('submit')
    await flushPromises()

    expect(send).toHaveBeenCalledWith(
      {
        firstName: 'Erika',
        lastName: 'Muster',
        email: 'erika@example.org',
        subject: 'Frage zum Stand',
        message: 'Hallo, habt ihr im März einen Stand?',
      },
      '',
    )
    expect(wrapper.find('form').exists()).toBe(false)
    expect(wrapper.text()).toContain('Danke für deine Nachricht')

    await wrapper.find('.contact__sent button').trigger('click')
    expect((wrapper.find('textarea').element as HTMLTextAreaElement).value).toBe('')
  })

  it('shows the backend field errors', async () => {
    vi.spyOn(contactApi, 'sendContactRequest').mockResolvedValue({
      ok: false,
      reason: 'invalid',
      errors: { email: 'Die E-Mail-Adresse ist ungültig.' },
    })
    const wrapper = await mountContact()
    await fillIn(wrapper)
    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(errorTexts(wrapper)).toEqual(['Die E-Mail-Adresse ist ungültig.'])
  })

  it('asks to try again later when rate limited or when sending fails', async () => {
    const send = vi
      .spyOn(contactApi, 'sendContactRequest')
      .mockResolvedValueOnce({ ok: false, reason: 'rate-limited', retryAfter: 60 })
      .mockRejectedValueOnce(new Error('offline'))
    const wrapper = await mountContact()
    await fillIn(wrapper)

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(wrapper.find('[role="alert"]').text()).toContain('Zu viele Anfragen, bitte später erneut versuchen.')

    await wrapper.find('form').trigger('submit')
    await flushPromises()
    expect(send).toHaveBeenCalledTimes(2)
    expect(wrapper.find('[role="alert"]').text()).toContain('später noch einmal')
  })
})
