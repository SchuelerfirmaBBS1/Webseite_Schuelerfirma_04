import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { sendContactRequest, submitContactRequest, type ContactForm } from '../contact'

const form: ContactForm = {
  firstName: 'Erika',
  lastName: 'Muster',
  email: 'erika@example.org',
  subject: 'Frage',
  message: 'Hallo!',
}

describe('api/contact', () => {
  beforeEach(() => {
    document.cookie = 'XSRF-TOKEN=token; path=/'
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/'
  })

  it('sends the form to the backend', async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 202 }))
    vi.stubGlobal('fetch', fetchMock)
    await expect(sendContactRequest(form, '')).resolves.toEqual({ ok: true })
    expect(fetchMock).toHaveBeenCalledWith('/api/public/contact-requests', expect.objectContaining({ method: 'POST' }))
  })

  it('posts the form with the honeypot field and the CSRF token', async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 202 }))
    vi.stubGlobal('fetch', fetchMock)

    await expect(submitContactRequest(form, '')).resolves.toEqual({ ok: true })

    const [path, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(path).toBe('/api/public/contact-requests')
    expect(init.method).toBe('POST')
    expect(JSON.parse(init.body as string)).toEqual({ ...form, website: '' })
    expect(new Headers(init.headers).get('X-XSRF-TOKEN')).toBe('token')
  })

  it('maps 400 field errors to the form fields', async () => {
    const problem = { status: 400, errors: { Email: ['Ungültige Adresse.'], '$.message': ['Zu lang.'] } }
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(
        Response.json(problem, { status: 400, headers: { 'Content-Type': 'application/problem+json' } }),
      ),
    )

    await expect(submitContactRequest(form, '')).resolves.toEqual({
      ok: false,
      reason: 'invalid',
      errors: { email: 'Ungültige Adresse.', message: 'Zu lang.' },
    })
  })

  it('reports 429 with the Retry-After seconds', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(new Response(null, { status: 429, headers: { 'Retry-After': '60' } })),
    )
    await expect(submitContactRequest(form, '')).resolves.toEqual({
      ok: false,
      reason: 'rate-limited',
      retryAfter: 60,
    })
  })

  it('throws on other statuses', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 500 })))
    await expect(submitContactRequest(form, '')).rejects.toThrow('status 500')
  })
})
