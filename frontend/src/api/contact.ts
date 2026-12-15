import { apiFetch, readProblem, retryAfterSeconds } from './http'

/** What a visitor enters in the contact form (issue #6). */
export interface ContactForm {
  firstName: string
  lastName: string
  email: string
  subject: string
  message: string
}

/** Maximum lengths, the same as the backend's (issue #6). */
export const CONTACT_LIMITS: Record<keyof ContactForm, number> = {
  firstName: 100,
  lastName: 100,
  email: 254,
  subject: 200,
  message: 5000,
}

/** Messages per field, keys like the form fields (firstName, email, ...). */
export type ContactFieldErrors = Partial<Record<keyof ContactForm, string>>

/** Outcome of sending the form; a network error or an unexpected status throws. */
export type ContactResult =
  | { ok: true }
  /** 400: invalid input, messages at the fields */
  | { ok: false; reason: 'invalid'; errors: ContactFieldErrors }
  /** 429: too many requests from this address */
  | { ok: false; reason: 'rate-limited'; retryAfter: number | null }

/**
 * PLACEHOLDER: the backend has no public contact endpoint yet (backend issue #15). Until then sending
 * only pretends to work and nothing reaches the team. Set to true once
 * POST /api/public/contact-requests exists on dev.
 */
export const CONTACT_ENDPOINT_READY = false

/** "FirstName" or "$.firstName" -> "firstName" */
function fieldKey(key: string): string {
  const name = key.startsWith('$.') ? key.slice(2) : key
  return name.charAt(0).toLowerCase() + name.slice(1)
}

/**
 * Sends the form as specified in issue #6: 202 without body, 400 with field errors, 429 when rate limited.
 * `website` is the honeypot field; people leave it empty, bots fill it in.
 */
export async function submitContactRequest(form: ContactForm, website: string): Promise<ContactResult> {
  const response = await apiFetch('/api/public/contact-requests', {
    method: 'POST',
    json: { ...form, website },
  })
  if (response.ok) {
    return { ok: true }
  }
  if (response.status === 400) {
    const problem = await readProblem(response)
    const errors: ContactFieldErrors = {}
    for (const [key, messages] of Object.entries(problem?.errors ?? {})) {
      const field = fieldKey(key)
      if (field in CONTACT_LIMITS && messages[0]) {
        errors[field as keyof ContactForm] = messages[0]
      }
    }
    return { ok: false, reason: 'invalid', errors }
  }
  if (response.status === 429) {
    return { ok: false, reason: 'rate-limited', retryAfter: retryAfterSeconds(response) }
  }
  throw new Error(`Sending the contact form failed with status ${response.status}`)
}

/** Sends the form; while the endpoint is missing it succeeds without a request (see CONTACT_ENDPOINT_READY). */
export async function sendContactRequest(form: ContactForm, website: string): Promise<ContactResult> {
  if (!CONTACT_ENDPOINT_READY) {
    return { ok: true }
  }
  return submitContactRequest(form, website)
}
