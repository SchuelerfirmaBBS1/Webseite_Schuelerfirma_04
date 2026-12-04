import type { Event } from '@/types/event'

/** An event prepared for display: parsed date, German label and ISO date for <time> */
export interface UpcomingEvent extends Event {
  date: Date
  /** e.g. "Sa., 5. Dezember 2026" */
  label: string
  /** e.g. "2026-12-05", for the datetime attribute */
  iso: string
}

const dateFormat = new Intl.DateTimeFormat('de-DE', {
  weekday: 'short',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
})

/** Parses the DD.MM.YYYY dates of the static event list */
export function parseEventDate(dateString: string): Date {
  const [day = 1, month = 1, year = 1970] = dateString.split('.').map(Number)
  return new Date(year, month - 1, day)
}

function isoDate(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

/**
 * Events from `today` on (an event today still counts), soonest first, at most `limit`.
 * The caller passes the current date, so the function stays pure and testable.
 */
export function getUpcomingEvents(list: Event[], today: Date, limit = 3): UpcomingEvent[] {
  const startOfDay = new Date(today)
  startOfDay.setHours(0, 0, 0, 0)

  return list
    .map((event) => {
      const date = parseEventDate(event.startDate)
      return { ...event, date, label: dateFormat.format(date), iso: isoDate(date) }
    })
    .filter((event) => event.date >= startOfDay)
    .sort((a, b) => a.date.getTime() - b.date.getTime())
    .slice(0, limit)
}
