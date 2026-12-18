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
    const cards = wrapper.findAll('.termine-liste .base-polaroid')

    expect(cards.map((card) => card.get('h3').text())).toEqual(['Weihnachtsmarkt', 'Messe'])
    expect(cards[0]!.get('time').text()).toBe('18 Dez')
    expect(cards[0]!.text()).toContain('14:00')
    expect(cards[0]!.text()).toContain('18:00')
    expect(wrapper.find('.termine-anzahl').exists()).toBe(false)
  })

  it('shows a multi-day event as one span', async () => {
    mockEvents([event({ startTime: '10:00', endDate: '2026-12-19', endTime: '14:00' })])
    const wrapper = await mountPage(TermineView)

    expect(wrapper.get('.event-meta').text()).toContain('Fr., 18. Dezember 2026, 10:00 Uhr bis Sa., 19. Dezember 2026, 14:00 Uhr')
  })

  it('offers a retry when the API fails, instead of claiming there are no events', async () => {
    mockEvents('error')
    const wrapper = await mountPage(TermineView)

    expect(wrapper.text()).toContain('konnten gerade nicht geladen werden')
    expect(wrapper.text()).not.toContain('Im Moment ist es ruhig.')
    expect(wrapper.find('.termine-anzahl').exists()).toBe(false)
  })

  it('shows the main photo on the card and opens all photos with the full text', async () => {
    HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '')
    })
    const description = 'Der ganze Text zum Weihnachtsmarkt.'
    mockEvents([event({ description, images: [photo(1), photo(2, true)] }), event({ id: 2, name: 'Messe' })])
    const wrapper = await mountPage(TermineView)
    const [withPhoto, withoutPhoto] = wrapper.findAll('.termine-liste .base-polaroid')

    expect(withoutPhoto!.find('img').exists()).toBe(false)
    expect(withoutPhoto!.get('.base-polaroid__open').attributes('aria-label')).toBe('Infos zu Messe ansehen')
    expect(withPhoto!.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(withPhoto!.findAll('.base-polaroid__sheet')).toHaveLength(1)
    const button = withPhoto!.get('.base-polaroid__open')
    expect(button.attributes('aria-label')).toBe('2 Fotos und Infos zu Weihnachtsmarkt ansehen')

    await button.trigger('click')
    await flushPromises()
    const lightbox = wrapper.get('dialog.base-lightbox')
    expect(lightbox.attributes('open')).toBeDefined()
    expect(lightbox.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(lightbox.get('[aria-live]').text()).toBe('Bild 1 von 2')
    expect(lightbox.get('.base-lightbox__info').text()).toContain(description)
  })

  it('says so when nothing is planned', async () => {
    mockEvents([])
    const wrapper = await mountPage(TermineView)

    expect(wrapper.text()).toContain('Im Moment ist es ruhig.')
    expect(wrapper.find('.keine-termine .base-decor').exists()).toBe(true)
  })
})

describe('ArchivView', () => {
  const past = [
    event({ id: 5, name: 'Tag der offenen Tür', startDate: '2026-11-21', images: [photo(1), photo(2, true), photo(3)] }),
    event({ id: 6, name: 'Sommerfest', description: 'Mit Waffeln', startDate: '2025-06-20', images: [] }),
  ]

  it('shows one polaroid per past event with its main photo', async () => {
    mockEvents([], past)
    const wrapper = await mountPage(ArchivView)
    const cards = wrapper.findAll('.bilderraster .base-polaroid')

    expect(cards.map((card) => card.get('h3').text())).toEqual(['Tag der offenen Tür', 'Sommerfest'])
    expect(cards[0]!.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(cards[0]!.findAll('.base-polaroid__sheet')).toHaveLength(1)
    expect(cards[0]!.get('.base-polaroid__open').attributes('aria-label')).toBe('3 Fotos und Infos zu Tag der offenen Tür ansehen')
    expect(cards[1]!.find('img').exists()).toBe(false)
    expect(cards[1]!.get('time').text()).toBe('20 Jun')
  })

  it('filters by year and search term', async () => {
    mockEvents([], past)
    const wrapper = await mountPage(ArchivView)

    expect(wrapper.findAll('select option').map((option) => option.text())).toEqual(['Alle Jahre', '2026', '2025'])
    await wrapper.get('select').setValue('2025')
    expect(wrapper.findAll('.bilderraster h3').map((h) => h.text())).toEqual(['Sommerfest'])

    await wrapper.get('select').setValue('Alle')
    await wrapper.get('input[type="search"]').setValue('waffeln')
    expect(wrapper.findAll('.bilderraster h3').map((h) => h.text())).toEqual(['Sommerfest'])
  })

  it('opens all photos of an event with the full text in the lightbox, main photo first', async () => {
    HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '')
    })
    mockEvents([], past)
    const wrapper = await mountPage(ArchivView)

    await wrapper.findAll('.bilderraster .base-polaroid__open')[1]!.trigger('click')
    await flushPromises()
    expect(wrapper.get('.base-lightbox__info').text()).toContain('Mit Waffeln')

    await wrapper.findAll('.bilderraster .base-polaroid__open')[0]!.trigger('click')
    await flushPromises()
    const lightbox = wrapper.get('dialog.base-lightbox')
    expect(lightbox.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(lightbox.get('[aria-live]').text()).toBe('Bild 1 von 3')
  })
})

describe('FrontpageView events teaser', () => {
  it('shows at most the next two events and always a card linking to all events', async () => {
    mockEvents([1, 2, 3, 4].map((id) => event({ id, name: `Termin ${id}` })))
    const wrapper = await mountPage(FrontpageView)

    expect(wrapper.findAll('.base-polaroid h3').map((h) => h.text())).toEqual([
      'Termin 1',
      'Termin 2',
      'Alle Termine entdecken',
    ])
    const allEvents = wrapper.get('.all-events-polaroid')
    expect(allEvents.get('a').attributes('href')).toBe('/termine')
    expect(allEvents.find('time').exists()).toBe(false)
    expect(allEvents.find('.base-polaroid__photo--muted').exists()).toBe(true)
    expect(allEvents.find('.base-sticker--terracotta svg').exists()).toBe(true)
    expect(allEvents.find('.base-polaroid__photo .base-decor').exists()).toBe(true)
    expect(wrapper.findAll('a[href="/termine"]')).toHaveLength(1)
    expect(wrapper.get('.base-polaroid time').text()).toBe('18 Dez')
    expect(wrapper.get('.base-polaroid .event-meta').text()).toContain('14:00 – 18:00 Uhr')
  })

  it('opens the photos and the full text of an event in the lightbox', async () => {
    const description = 'Ein langer Text über den Weihnachtsmarkt, der auf der Karte abgeschnitten wird.'
    HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '')
    })
    mockEvents([event({ description, images: [photo(1), photo(2, true)] })])
    const wrapper = await mountPage(FrontpageView)

    const card = wrapper.get('.base-polaroid')
    expect(card.findAll('.base-polaroid__sheet')).toHaveLength(1)
    expect(card.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')

    await card.get('.base-polaroid__open').trigger('click')
    await flushPromises()
    const lightbox = wrapper.get('.base-lightbox')
    expect(lightbox.get('img').attributes('src')).toBe('/api/public/events/5/images/2/file')
    expect(lightbox.text()).toContain('Bild 1 von 2')
    expect(lightbox.get('.base-lightbox__info').text()).toContain(description)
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
    expect(wrapper.find('.all-events-polaroid').exists()).toBe(true)
  })

  it('shows only the note, without the card to all events, when none are upcoming', async () => {
    mockEvents([])
    const wrapper = await mountPage(FrontpageView)

    expect(wrapper.get('.no-events').text()).toContain('keine kommenden Termine')
    expect(wrapper.find('.base-polaroid').exists()).toBe(false)
  })

  it('links to the archive at the bottom of the section', async () => {
    mockEvents([])
    const wrapper = await mountPage(FrontpageView)

    const link = wrapper.get('.events-preview-section .archive-link')
    expect(link.attributes('href')).toBe('/archiv')
    expect(link.text()).toContain('Vergangene Termine im Archiv')
  })
})
