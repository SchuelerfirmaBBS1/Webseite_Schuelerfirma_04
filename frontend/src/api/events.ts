// Client for the events (#14): public lists and details (/api/public/events; PublicEventsController) and
// the management (/api/admin/events, /api/admin/events/{id}/images; AdminEventsController,
// AdminEventImagesController). Every event is public at once, so there is no admin list: the admin page
// reads the public lists. Dates and times are local Berlin time ("2026-12-05", "18:00"), no time zones.
// Admin calls: 401/403 throw SessionExpiredError/ForbiddenError (handled by useAdminErrors).

import { apiFetch } from './http'
import type { PublicImage } from './catalog'
import { imagesApi, type AdminImage, type ImagesApi } from './images'
import { mutation, readJson, type MutationResult } from './results'

/** Limits of the backend (Domain/Event.cs), mirrored for maxlength hints. */
export const EVENT_NAME_MAX = 200
export const EVENT_LOCATION_MAX = 200
export const EVENT_DESCRIPTION_MAX = 4000

/** The fields every event has, public or admin. */
export interface EventFields {
  name: string
  /** Plain text: render with {{ }}, never v-html */
  description: string | null
  location: string
  /** First day, "2026-12-05" */
  startDate: string
  /** "18:00"; null = all day */
  startTime: string | null
  /** Last day; null = ends on the start day */
  endDate: string | null
  /** "20:00"; only together with a start time */
  endTime: string | null
}

/** An event as visitors see it (PublicEventResponse); images ordered by the team's sort order. */
export interface PublicEvent extends EventFields {
  id: number
  images: PublicImage[]
}

/** An event as the admin area sees it (EventResponse), with the image data needed to edit them. */
export interface AdminEvent extends EventFields {
  eventId: number
  images: AdminImage[]
}

/** Body of create and update (SaveEventRequest); update replaces all fields. */
export type SaveEventRequest = EventFields

/** upcoming: not ended yet (running ones included), soonest first. past: ended, most recent first. */
export type EventListMode = 'upcoming' | 'past'

/** All upcoming or all past events (not paged). */
export async function listPublicEvents(mode: EventListMode): Promise<PublicEvent[]> {
  const response = await apiFetch(`/api/public/events?mode=${mode}`)
  if (!response.ok) {
    throw new Error(`Loading the events failed with status ${response.status}`)
  }
  return (await response.json()) as PublicEvent[]
}

/** One event with its images (events.update); null if it does not exist (any more). */
export async function getEvent(eventId: number): Promise<AdminEvent | null> {
  const response = await apiFetch(`/api/admin/events/${eventId}`)
  if (response.status === 404) {
    return null
  }
  return readJson(response, 'Loading the event')
}

export async function createEvent(request: SaveEventRequest): Promise<MutationResult<AdminEvent>> {
  const response = await apiFetch('/api/admin/events', { method: 'POST', json: request })
  return mutation(response, 'Creating the event')
}

/** Replaces all fields of an event; its images stay as they are. */
export async function updateEvent(eventId: number, request: SaveEventRequest): Promise<MutationResult<AdminEvent>> {
  const response = await apiFetch(`/api/admin/events/${eventId}`, { method: 'PUT', json: request })
  return mutation(response, 'Updating the event')
}

/** Deletes an event together with its images. */
export async function deleteEvent(eventId: number): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/events/${eventId}`, { method: 'DELETE' })
  return mutation(response, 'Deleting the event')
}

/** The image endpoints of one event (images.upload, images.update, images.delete). */
export function eventImagesApi(eventId: number): ImagesApi {
  return imagesApi(`/api/admin/events/${eventId}/images`)
}
