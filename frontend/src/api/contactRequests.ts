// Client for the contact requests and the contact address in the admin area
// (/api/admin/contact-requests, AdminContactRequestsController; /api/admin/settings, AdminSettingsController).
// All texts of a request come from strangers: show them only as text, never as HTML (no v-html).
// 401/403 throw SessionExpiredError/ForbiddenError (handled by useAdminErrors).

import { apiFetch, assertAuthorized } from './http'
import { mutation, readJson, type MutationResult } from './results'

export type { FieldErrors, MutationResult } from './results'

/** Processing status, exactly as the backend writes it */
export type ContactRequestStatus = 'New' | 'InProgress' | 'Done'

/** A request in the list, without the message (ContactRequestSummaryResponse). createdAt is ISO in UTC. */
export interface ContactRequestSummary {
  contactRequestId: number
  firstName: string
  lastName: string
  email: string
  subject: string
  createdAt: string
  status: ContactRequestStatus
}

/** A request with its message (ContactRequestResponse); the message may contain line breaks. */
export interface ContactRequest extends ContactRequestSummary {
  message: string
}

/** One page of the list, newest first (ContactRequestPageResponse). */
export interface ContactRequestPage {
  items: ContactRequestSummary[]
  page: number
  pageSize: number
  totalCount: number
}

export interface AdminSettings {
  /** Address that receives the notification mails; null while none is set */
  contactEmail: string | null
}

export interface UpdatedSettings extends AdminSettings {
  /** Mails that had failed for lack of an address and go out now */
  requeuedEmails: number
}

/** Requests per page in the admin list (backend allows 1 to 100) */
export const CONTACT_REQUEST_PAGE_SIZE = 20

/** One page of requests with the given status (contact-requests.read). */
export async function listContactRequests(status: ContactRequestStatus, page: number): Promise<ContactRequestPage> {
  const query = new URLSearchParams({ status, page: String(page), pageSize: String(CONTACT_REQUEST_PAGE_SIZE) })
  return readJson(await apiFetch(`/api/admin/contact-requests?${query}`), 'Loading the contact requests')
}

/** One request with its message; null if it does not exist (any more). */
export async function getContactRequest(id: number): Promise<ContactRequest | null> {
  const response = await apiFetch(`/api/admin/contact-requests/${id}`)
  if (response.status === 404) {
    return null
  }
  return readJson(response, 'Loading the contact request')
}

/** Sets the processing status (contact-requests.update). */
export async function updateContactRequestStatus(
  id: number,
  status: ContactRequestStatus,
): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/contact-requests/${id}/status`, { method: 'PUT', json: { status } })
  return mutation(response, 'Updating the contact request')
}

/** Deletes the request with its mail state (contact-requests.delete). */
export async function deleteContactRequest(id: number): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/contact-requests/${id}`, { method: 'DELETE' })
  return mutation(response, 'Deleting the contact request')
}

/** Sends the notification mail of a request again, to the address valid now (emails.manage). */
export async function resendContactRequestEmail(id: number): Promise<MutationResult<void>> {
  const response = await apiFetch(`/api/admin/contact-requests/${id}/email`, { method: 'POST' })
  // 202 Accepted has no body, which `mutation` would try to read
  if (response.status === 202) {
    assertAuthorized(response)
    return { ok: true, value: undefined }
  }
  return mutation(response, 'Sending the notification mail')
}

/** The settings of the admin panel (settings.manage). */
export async function getSettings(): Promise<AdminSettings> {
  return readJson(await apiFetch('/api/admin/settings'), 'Loading the settings')
}

/** Changes the address that receives the notification mails (settings.manage). */
export async function updateContactEmail(contactEmail: string): Promise<MutationResult<UpdatedSettings>> {
  const response = await apiFetch('/api/admin/settings', { method: 'PUT', json: { contactEmail } })
  return mutation(response, 'Saving the contact address')
}
