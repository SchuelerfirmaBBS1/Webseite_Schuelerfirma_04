import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import { CalendarDays, Printer } from '@lucide/vue'
import BaseIconBadge from '../BaseIconBadge.vue'
import BaseInfoCard from '../BaseInfoCard.vue'
import BaseFeatureList from '../BaseFeatureList.vue'
import BaseEventList from '../BaseEventList.vue'
import { getUpcomingEvents } from '@/utils/upcomingEvents'

describe('BaseIconBadge', () => {
  it('adds modifier classes only for non-default props', () => {
    expect(mount(BaseIconBadge, { props: { icon: Printer } }).classes()).toEqual(['base-icon-badge'])
    const classes = mount(BaseIconBadge, {
      props: { icon: Printer, tone: 'cream', shape: 'blob', size: 'lg' },
    }).classes()
    expect(classes).toEqual(
      expect.arrayContaining(['base-icon-badge--cream', 'base-icon-badge--blob', 'base-icon-badge--lg']),
    )
  })
})

describe('BaseInfoCard', () => {
  it('renders label, value and detail, as a p when asked', () => {
    const wrapper = mount(BaseInfoCard, {
      props: { label: 'Nächster Stand', icon: CalendarDays, as: 'p' },
      slots: { default: '<time datetime="2027-03-14">14. März</time>', detail: 'Messe' },
    })
    expect(wrapper.element.tagName).toBe('P')
    expect(wrapper.text()).toContain('Nächster Stand')
    expect(wrapper.find('time').attributes('datetime')).toBe('2027-03-14')
    expect(wrapper.find('.base-info-card__detail').text()).toBe('Messe')
  })

  it('leaves out the icon and detail when not given', () => {
    const wrapper = mount(BaseInfoCard, { props: { label: 'Fakt' }, slots: { default: 'Wert' } })
    expect(wrapper.find('.base-info-card__icon').exists()).toBe(false)
    expect(wrapper.find('.base-info-card__detail').exists()).toBe(false)
    expect(wrapper.find('.base-info-card__media').exists()).toBe(false)
    expect(wrapper.classes()).not.toContain('base-info-card--media')
  })

  it('shows the media slot below the fact', () => {
    const wrapper = mount(BaseInfoCard, {
      props: { label: 'Adresse' },
      slots: { default: 'BBS I', media: '<div class="map">Karte</div>' },
    })
    expect(wrapper.classes()).toContain('base-info-card--media')
    expect(wrapper.find('.base-info-card__media .map').exists()).toBe(true)
  })
})

describe('BaseFeatureList', () => {
  it('renders one item per entry with the given heading level and optional link', () => {
    const wrapper = mount(BaseFeatureList, {
      props: {
        level: 4,
        items: [
          { icon: Printer, title: 'Print', text: 'A', href: '#print', linkLabel: 'Mehr zu Print' },
          { icon: Printer, title: 'Bite', text: 'B' },
        ],
      },
    })
    expect(wrapper.findAll('li')).toHaveLength(2)
    expect(wrapper.findAll('h4').map((h) => h.text())).toEqual(['Print', 'Bite'])
    expect(wrapper.findAll('a')).toHaveLength(1)
    expect(wrapper.find('a').attributes('href')).toBe('#print')
  })
})

describe('BaseEventList', () => {
  const events = getUpcomingEvents(
    [{ startDate: '05.12.2026', startTime: '14:00', name: 'Basar', location: 'BBS I Lüneburg' }],
    new Date(2026, 0, 1),
  )

  it('shows day, month and weekday with a machine-readable date', () => {
    const wrapper = mount(BaseEventList, { props: { events } })
    expect(wrapper.find('time').attributes('datetime')).toBe('2026-12-05')
    expect(wrapper.find('.base-event-list__day').text()).toBe('5.')
    expect(wrapper.find('.base-event-list__month').text()).toBe('Dezember')
    expect(wrapper.find('.base-event-list__weekday').text()).toBe('Samstag')
    expect(wrapper.find('h3').text()).toBe('Basar')
  })

  it('shows the empty slot without events', () => {
    const wrapper = mount(BaseEventList, { props: { events: [] }, slots: { empty: 'Keine Termine' } })
    expect(wrapper.find('ol').exists()).toBe(false)
    expect(wrapper.text()).toBe('Keine Termine')
  })
})
