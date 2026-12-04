import { describe, expect, it } from 'vitest'
import type { Event } from '@/types/event'
import { getUpcomingEvents, parseEventDate } from '../upcomingEvents'

const list: Event[] = [
  { startDate: '05.12.2026', name: 'Basar', location: 'BBS I Lüneburg' },
  { startDate: '20.01.2027', name: 'Messe', location: 'BBS I Lüneburg' },
  { startDate: '21.11.2026', name: 'Tag der offenen Tür', location: 'BBS I Lüneburg' },
  { startDate: '28.11.2026', name: 'Heute', location: 'BBS I Lüneburg' },
  { startDate: '01.03.2027', name: 'Später', location: 'BBS I Lüneburg' },
]

describe('getUpcomingEvents', () => {
  const today = new Date(2026, 10, 28, 15, 30)

  it('drops past events, keeps today, sorts by date and limits to three', () => {
    const names = getUpcomingEvents(list, today).map((event) => event.name)
    expect(names).toEqual(['Heute', 'Basar', 'Messe'])
  })

  it('adds a German label and an ISO date', () => {
    const [first] = getUpcomingEvents(list, today, 1)
    expect(first?.iso).toBe('2026-11-28')
    expect(first?.label).toBe('Sa., 28. November 2026')
  })

  it('returns an empty list when nothing is planned', () => {
    expect(getUpcomingEvents(list, new Date(2028, 0, 1))).toEqual([])
  })
})

describe('parseEventDate', () => {
  it('reads DD.MM.YYYY as a local date', () => {
    expect(parseEventDate('05.12.2026')).toEqual(new Date(2026, 11, 5))
  })
})
