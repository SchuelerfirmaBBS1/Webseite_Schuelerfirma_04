import { afterEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter } from 'vue-router'
import { defineComponent, h, type Component } from 'vue'
import type { PublicEvent } from '@/api/events'
import TermineView from '../TermineView.vue'
import ArchivView from '../ArchivView.vue'
import FrontpageView from '../FrontpageView.vue'

const Empty = defineComponent({ render: () => h('div') })

function event(overrides: Partial<PublicEvent>): PublicEvent {
  return {
    id: 1,
    name: 'Weihnachtsmarkt',
    description: null,
    location: 'BBS I Lüneburg',
    startDate: '2026-12-18',
    startTime: '14:00',
    endDate: null,
    endTime: '18:00',
    images: [],
    ...overrides,
  }
}

const photo = (n: number, isPrimary = false) => ({
  url: `/api/public/events/5/images/${n}/file`,
  description: `Foto ${n}`,
  isPrimary,
})

/** Answers the two event lists; anything else fails. */
function mockEvents(upcoming: PublicEvent[] | 'error', past: PublicEvent[] = []) {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (path: string) => {
      if (path === '/api/public/events?mode=upcoming') {
        return upcoming === 'error' ? new Response(null, { status: 500 }) : Response.json(upcoming)
      }
      if (path === '/api/public/events?mode=past') return Response.json(past)
      return new Response(null, { status: 404 })
    }),
  )
}

async function mountPage(component: Component) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/', component: Empty },
      { path: '/termine', component: Empty },
      { path: '/archiv', component: Empty },
      { path: '/ueber-uns', component: Empty },
    ],
  })
  await router.push('/')
  const wrapper = mount(component, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()
  return wrapper
}

afterEach(() => {
  vi.unstubAllGlobals()
  document.body.innerHTML = ''
})

describe('TermineView', () => {
  it('lists the upcoming events from the API with day, month and times', async () => {
    mockEvents([event({}), event({ id: 2, name: 'Messe', startDate: '2027-01-20', startTime: null, endTime: null })])
    const wrapper = await mountPage(TermineView)
    const cards = wrapper.findAll('.termin-eintrag')

    expect(cards.map((card) => card.get('h3').text())).toEqual(['Weihnachtsmarkt', 'Messe'])
    expect(cards[0]!.get('.datum-tag').text()).toBe('18')
    expect(cards[0]!.get('.datum-monat').text()).toBe('DEZ')
    expect(cards[0]!.text()).toContain('14:00')
    expect(cards[0]!.text()).toContain('18:00')
    expect(wrapper.get('.termine-anzahl').text()).toBe('2 Termine')
  })

  it('shows a multi-day event as one span', async () => {
    mockEvents([event({ startTime: '10:00', endDate: '2026-12-19', endTime: '14:00' })])
    const wrapper = await mountPage(TermineView)

    expect(wrapper.get('.termin-meta').text()).toContain('Fr., 18. Dezember 2026, 10:00 Uhr bis Sa., 19. Dezember 2026, 14:00 Uhr')
  })

  it('offers a retry when the API fails, instead of claiming there are no events', async () => {
    mockEvents('error')
    const wrapper = await mountPage(TermineView)

    expect(wrapper.text()).toContain('konnten gerade nicht geladen werden')
    expect(wrapper.text()).not.toContain('Im Moment ist es ruhig.')
    expect(wrapper.find('.termine-anzahl').exists()).toBe(false)
  })

  it('shows the main photo on the card and opens all photos in big', async () => {
    HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '')
    })
    mockEvents([event({ images: [photo(1), photo(2, true)] }), event({ id: 2, name: 'Messe' })])
    const wrapper = await mountPage(TermineView)
    const [withPhoto, withoutPhoto] = wrapper.findAll('.termin-eintrag')

    expect(withoutPhoto!.find('.termin-foto').exists()).toBe(false)
    const button = withPhoto!.get('.termin-foto')
    expect(button.attributes('aria-label')).toBe('2 Fotos von Weihnachtsmarkt ansehen')
    expect(button.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')

    await button.trigger('click')
    await flushPromises()
    const lightbox = wrapper.get('dialog.base-lightbox')
    expect(lightbox.attributes('open')).toBeDefined()
    expect(lightbox.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(lightbox.get('[aria-live]').text()).toBe('Bild 1 von 2')
  })

  it('says so when nothing is planned', async () => {
    mockEvents([])
    const wrapper = await mountPage(TermineView)

    expect(wrapper.text()).toContain('Im Moment ist es ruhig.')
  })
})

describe('ArchivView', () => {
  const past = [
    event({ id: 5, name: 'Tag der offenen Tür', startDate: '2026-11-21', images: [photo(1), photo(2, true), photo(3)] }),
    event({ id: 6, name: 'Sommerfest', description: 'Mit Waffeln', startDate: '2025-06-20', images: [] }),
  ]

  it('shows one card per past event with its main photo', async () => {
    mockEvents([], past)
    const wrapper = await mountPage(ArchivView)
    const cards = wrapper.findAll('.galerie-karte')

    expect(cards.map((card) => card.get('h3').text())).toEqual(['Tag der offenen Tür', 'Sommerfest'])
    expect(cards[0]!.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(cards[0]!.text()).toContain('3 Fotos ansehen')
    expect(cards[1]!.text()).toContain('Noch keine Fotos')
  })

  it('filters by year and search term', async () => {
    mockEvents([], past)
    const wrapper = await mountPage(ArchivView)

    expect(wrapper.findAll('select option').map((option) => option.text())).toEqual(['Alle Jahre', '2026', '2025'])
    await wrapper.get('select').setValue('2025')
    expect(wrapper.findAll('.galerie-karte h3').map((h) => h.text())).toEqual(['Sommerfest'])

    await wrapper.get('select').setValue('Alle')
    await wrapper.get('input[type="search"]').setValue('waffeln')
    expect(wrapper.findAll('.galerie-karte h3').map((h) => h.text())).toEqual(['Sommerfest'])
  })

  it('opens all photos of an event in the lightbox, main photo first, and browses them', async () => {
    mockEvents([], past)
    const wrapper = await mountPage(ArchivView)

    await wrapper.findAll('.galerie-karte')[0]!.trigger('click')
    const lightbox = () => document.querySelector('.lightbox')!
    const shown = () => lightbox().querySelector('img')!.getAttribute('src')

    expect(shown()).toBe('/api/public/events/5/images/2/file')
    expect(lightbox().textContent).toContain('Foto 1 von 3')

    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowRight' }))
    await flushPromises()
    expect(shown()).toBe('/api/public/events/5/images/1/file')

    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }))
    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowLeft' }))
    await flushPromises()
    expect(shown()).toBe('/api/public/events/5/images/3/file')

    window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))
    await flushPromises()
    expect(document.querySelector('.lightbox')).toBeNull()
  })
})

describe('FrontpageView events teaser', () => {
  it('shows at most the next three events', async () => {
    mockEvents([1, 2, 3, 4].map((id) => event({ id, name: `Termin ${id}` })))
    const wrapper = await mountPage(FrontpageView)

    expect(wrapper.findAll('.event-preview-card h3').map((h) => h.text())).toEqual(['Termin 1', 'Termin 2', 'Termin 3'])
    expect(wrapper.get('.event-preview-card .event-day').text()).toBe('18')
    expect(wrapper.get('.event-preview-card .event-month').text()).toBe('DEZ')
  })

  it('shows a multi-day event as one span', async () => {
    mockEvents([event({ startTime: '10:00', endDate: '2026-12-19', endTime: '14:00' })])
    const wrapper = await mountPage(FrontpageView)

    expect(wrapper.get('.event-meta').text()).toContain('Fr., 18. Dezember 2026, 10:00 Uhr bis Sa., 19. Dezember 2026, 14:00 Uhr')
  })

  it('points to the Termine page when the API fails', async () => {
    mockEvents('error')
    const wrapper = await mountPage(FrontpageView)

    expect(wrapper.get('.no-events').text()).toContain('konnten gerade nicht geladen werden')
  })
})
