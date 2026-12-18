import type { PublicEvent } from '@/api/events'
import type { PublicImage } from '@/api/catalog'

/** The main photo, else the first one; null without photos */
export function mainPhoto(event: Pick<PublicEvent, 'images'>): PublicImage | null {
  return event.images.find((image) => image.isPrimary) ?? event.images[0] ?? null
}

/** All photos, main photo first, the others in the team's order */
export function photosOf(event: Pick<PublicEvent, 'images'>): PublicImage[] {
  const main = mainPhoto(event)
  return main ? [main, ...event.images.filter((image) => image !== main)] : []
}

/** Alt text: the team's description, else "Foto 2 von Weihnachtsmarkt" */
export function photoAlt(image: PublicImage, event: Pick<PublicEvent, 'name'>, index: number): string {
  return image.description ?? `Foto ${index + 1} von ${event.name}`
}
