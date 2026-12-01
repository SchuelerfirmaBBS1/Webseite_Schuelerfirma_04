import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { apiFetch, CsrfError, readCsrfToken, retryAfterSeconds } from '../http'

const csrfRejection = () =>
  Response.json(
    { title: 'Sicherheitstoken fehlt oder ist ungültig', status: 400 },
    { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
  )

function setCsrfCookie(value: string) {
  document.cookie = `XSRF-TOKEN=${value}; path=/`
}

function clearCsrfCookie() {
  document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/'
}

/** Header value the mocked fetch received in call number `call` (0-based). */
function sentToken(fetchMock: ReturnType<typeof vi.fn>, call: number): string | null {
  const init = fetchMock.mock.calls[call]?.[1] as RequestInit | undefined
  return new Headers(init?.headers).get('X-XSRF-TOKEN')
}

describe('api/http', () => {
  beforeEach(() => {
    clearCsrfCookie()
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    clearCsrfCookie()
  })

  it('reads the CSRF cookie', () => {
    expect(readCsrfToken()).toBeNull()
    setCsrfCookie('abc%3D')
    expect(readCsrfToken()).toBe('abc=')
  })

  it('sends no token with GET requests', async () => {
    setCsrfCookie('token-1')
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 204 }))
    vi.stubGlobal('fetch', fetchMock)

    await apiFetch('/api/auth/me')

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(sentToken(fetchMock, 0)).toBeNull()
  })

  it('sends the current cookie value with writing requests, plus a JSON body', async () => {
    setCsrfCookie('token-1')
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 204 }))
    vi.stubGlobal('fetch', fetchMock)

    await apiFetch('/api/auth/login', { method: 'POST', json: { username: 'admin' } })

    const init = fetchMock.mock.calls[0]?.[1] as RequestInit
    expect(sentToken(fetchMock, 0)).toBe('token-1')
    expect(new Headers(init.headers).get('Content-Type')).toBe('application/json')
    expect(init.body).toBe('{"username":"admin"}')
  })

  it('fetches a token first when the cookie is missing', async () => {
    const fetchMock = vi.fn().mockImplementation(async (path: string) => {
      if (path === '/api/auth/csrf') {
        setCsrfCookie('fresh')
      }
      return new Response(null, { status: 204 })
    })
    vi.stubGlobal('fetch', fetchMock)

    await apiFetch('/api/auth/logout', { method: 'POST' })

    expect(fetchMock.mock.calls.map((call) => call[0])).toEqual(['/api/auth/csrf', '/api/auth/logout'])
    expect(sentToken(fetchMock, 1)).toBe('fresh')
  })

  it('refreshes the token and retries once when the backend rejects it', async () => {
    setCsrfCookie('stale')
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(csrfRejection())
      .mockImplementationOnce(async () => {
        setCsrfCookie('fresh')
        return new Response(null, { status: 204 })
      })
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
    vi.stubGlobal('fetch', fetchMock)

    const response = await apiFetch('/api/auth/logout', { method: 'POST' })

    expect(response.status).toBe(204)
    expect(fetchMock.mock.calls.map((call) => call[0])).toEqual([
      '/api/auth/logout',
      '/api/auth/csrf',
      '/api/auth/logout',
    ])
    expect(sentToken(fetchMock, 0)).toBe('stale')
    expect(sentToken(fetchMock, 2)).toBe('fresh')
  })

  it('throws CsrfError when the token is still rejected after the retry', async () => {
    setCsrfCookie('stale')
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(csrfRejection())
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(csrfRejection())
    vi.stubGlobal('fetch', fetchMock)

    await expect(apiFetch('/api/auth/logout', { method: 'POST' })).rejects.toBeInstanceOf(CsrfError)
    expect(fetchMock).toHaveBeenCalledTimes(3)
  })

  it('returns other 400 responses without retrying', async () => {
    setCsrfCookie('token-1')
    const fetchMock = vi.fn().mockResolvedValue(
      Response.json({ title: 'One or more validation errors occurred.' }, { status: 400 }),
    )
    vi.stubGlobal('fetch', fetchMock)

    const response = await apiFetch('/api/auth/login', { method: 'POST', json: {} })

    expect(response.status).toBe(400)
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('gives every request a timeout signal, so an unreachable backend cannot block forever', async () => {
    setCsrfCookie('token-1')
    const fetchMock = vi.fn().mockResolvedValue(new Response(null, { status: 204 }))
    vi.stubGlobal('fetch', fetchMock)

    await apiFetch('/api/auth/me')
    await apiFetch('/api/auth/logout', { method: 'POST' })

    for (const call of fetchMock.mock.calls) {
      expect((call[1] as RequestInit).signal).toBeInstanceOf(AbortSignal)
    }
  })

  it('reads Retry-After in seconds', () => {
    expect(retryAfterSeconds(new Response(null, { status: 429, headers: { 'Retry-After': '42' } }))).toBe(42)
    expect(retryAfterSeconds(new Response(null, { status: 429 }))).toBeNull()
  })
})
