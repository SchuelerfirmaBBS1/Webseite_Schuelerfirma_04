import type { EventFields } from '@/api/events'

type EventWhen = Pick<EventFields, 'startDate' | 'startTime' | 'endDate' | 'endTime'>

const dayFormat = new Intl.DateTimeFormat('de-DE', {
  weekday: 'short',
  day: 'numeric',
  month: 'long',
  year: 'numeric',
})

/**
 * "2026-12-05" as a local Date at midnight. Event dates are Berlin calendar days without a time zone;
 * `new Date("2026-12-05")` would read them as UTC and can land on the previous day.
 */
export function parseLocalDate(isoDate: string): Date {
  const [year = 1970, month = 1, day = 1] = isoDate.split('-').map(Number)
  return new Date(year, month - 1, day)
}

/** "2026-12-05" -> "Sa., 5. Dezember 2026" */
export function formatEventDay(isoDate: string): string {
  return dayFormat.format(parseLocalDate(isoDate))
}

/**
 * When an event takes place, as one German line:
 * - "Sa., 5. Dezember 2026" (all day)
 * - "Sa., 5. Dezember 2026, 18:00 Uhr" / "Sa., 5. Dezember 2026, 18:00 bis 20:00 Uhr"
 * - "Sa., 5. Dezember 2026 bis Mo., 7. Dezember 2026" (several days, times after their day)
 */
export function formatEventWhen(event: EventWhen): string {
  const start = formatEventDay(event.startDate)
  const endsLater = event.endDate !== null && event.endDate !== event.startDate

  if (!endsLater) {
    if (event.startTime === null) return start
    const until = event.endTime === null ? '' : ` bis ${event.endTime}`
    return `${start}, ${event.startTime}${until} Uhr`
  }

  const end = formatEventDay(event.endDate!)
  const startPart = event.startTime === null ? start : `${start}, ${event.startTime} Uhr`
  const endPart = event.endTime === null ? end : `${end}, ${event.endTime} Uhr`
  return `${startPart} bis ${endPart}`
}
