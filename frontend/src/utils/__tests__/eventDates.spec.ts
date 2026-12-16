import { describe, expect, it } from 'vitest'
import { formatEventWhen, parseLocalDate } from '../eventDates'

const day = { startDate: '2026-12-05', startTime: null, endDate: null, endTime: null }

describe('parseLocalDate', () => {
  it('reads the calendar day as a local date, not as UTC', () => {
    const date = parseLocalDate('2026-12-05')
    expect([date.getFullYear(), date.getMonth(), date.getDate(), date.getHours()]).toEqual([2026, 11, 5, 0])
  })
})

describe('formatEventWhen', () => {
  it('shows an all-day event as its day', () => {
    expect(formatEventWhen(day)).toBe('Sa., 5. Dezember 2026')
  })

  it('adds the start time and the end time', () => {
    expect(formatEventWhen({ ...day, startTime: '18:00' })).toBe('Sa., 5. Dezember 2026, 18:00 Uhr')
    expect(formatEventWhen({ ...day, startTime: '18:00', endTime: '20:00' })).toBe(
      'Sa., 5. Dezember 2026, 18:00 bis 20:00 Uhr',
    )
  })

  it('shows several days with each time after its day', () => {
    expect(formatEventWhen({ ...day, endDate: '2026-12-07' })).toBe('Sa., 5. Dezember 2026 bis Mo., 7. Dezember 2026')
    expect(formatEventWhen({ ...day, startTime: '10:00', endDate: '2026-12-07', endTime: '14:00' })).toBe(
      'Sa., 5. Dezember 2026, 10:00 Uhr bis Mo., 7. Dezember 2026, 14:00 Uhr',
    )
  })

  it('treats an end day equal to the start day as one day', () => {
    expect(formatEventWhen({ ...day, endDate: '2026-12-05' })).toBe('Sa., 5. Dezember 2026')
  })
})
