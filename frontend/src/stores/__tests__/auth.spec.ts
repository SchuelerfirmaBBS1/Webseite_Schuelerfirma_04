import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useAuthStore } from '../auth'

const me = {
  userId: 1,
  username: 'admin',
  email: 'admin@example.org',
  role: 'Admin',
  permissions: ['events.create', 'users.manage'],
  mustChangePassword: false,
}

const noContent = () => new Response(null, { status: 204 })

function mockFetch(...responses: Response[]) {
  const fetchMock = vi.fn()
  for (const response of responses) {
    fetchMock.mockResolvedValueOnce(response)
  }
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

describe('auth store', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    // A CSRF cookie is present, so apiFetch does not fetch one before writing requests
    document.cookie = 'XSRF-TOKEN=test-token; path=/'
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/'
  })

  it('starts logged out and not loaded', () => {
    const store = useAuthStore()
    expect(store.isLoggedIn).toBe(false)
    expect(store.loaded).toBe(false)
    expect(store.mustChangePassword).toBe(false)
  })

  it('fetches a fresh CSRF token, logs in and loads the user', async () => {
    const fetchMock = mockFetch(noContent(), noContent(), Response.json(me))
    const store = useAuthStore()

    const result = await store.login({ username: 'admin', password: 'secret' })

    expect(result).toEqual({ ok: true })
    expect(store.isLoggedIn).toBe(true)
    expect(store.user).toEqual(me)
    expect(fetchMock.mock.calls.map((call) => call[0])).toEqual([
      '/api/auth/csrf',
      '/api/auth/login',
      '/api/auth/me',
    ])
    const loginInit = fetchMock.mock.calls[1]?.[1] as RequestInit
    expect(loginInit.method).toBe('POST')
    expect(new Headers(loginInit.headers).get('X-XSRF-TOKEN')).toBe('test-token')
  })

  it('sends the username in lower case, the password unchanged', async () => {
    const fetchMock = mockFetch(noContent(), noContent(), Response.json(me))
    const store = useAuthStore()

    await store.login({ username: ' ADMIN ', password: 'Secret' })

    const body = JSON.parse((fetchMock.mock.calls[1]![1] as RequestInit).body as string)
    expect(body).toEqual({ username: 'admin', password: 'Secret' })
  })

  it('reports rejected credentials and stays logged out', async () => {
    const fetchMock = mockFetch(noContent(), new Response(null, { status: 401 }))
    const store = useAuthStore()

    const result = await store.login({ username: 'admin', password: 'wrong' })

    expect(result).toEqual({ ok: false, reason: 'rejected' })
    expect(store.isLoggedIn).toBe(false)
    expect(fetchMock).toHaveBeenCalledTimes(2)
  })

  it('reports the rate limit with Retry-After', async () => {
    mockFetch(noContent(), new Response(null, { status: 429, headers: { 'Retry-After': '30' } }))
    const store = useAuthStore()

    const result = await store.login({ username: 'admin', password: 'secret' })

    expect(result).toEqual({ ok: false, reason: 'rate-limited', retryAfter: 30 })
  })

  it('throws when the backend fails', async () => {
    mockFetch(noContent(), new Response(null, { status: 500 }))
    const store = useAuthStore()

    await expect(store.login({ username: 'admin', password: 'secret' })).rejects.toThrow()
  })

  it('treats a 401 from /me as logged out', async () => {
    mockFetch(new Response(null, { status: 401 }))
    const store = useAuthStore()

    await store.loadUser()

    expect(store.loaded).toBe(true)
    expect(store.isLoggedIn).toBe(false)
  })

  it('shares one /me request between parallel session checks', async () => {
    const fetchMock = mockFetch(Response.json(me))
    const store = useAuthStore()

    await Promise.all([store.loadUser(), store.loadUser()])

    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(store.isLoggedIn).toBe(true)
  })

  it('clears the user on logout', async () => {
    mockFetch(Response.json(me), noContent())
    const store = useAuthStore()
    await store.loadUser()

    await store.logout()

    expect(store.isLoggedIn).toBe(false)
  })

  it('checks permissions from /me', async () => {
    mockFetch(Response.json(me))
    const store = useAuthStore()
    expect(store.can('users.manage')).toBe(false)

    await store.loadUser()

    expect(store.can('users.manage')).toBe(true)
    expect(store.can('settings.manage')).toBe(false)
  })

  it('exposes mustChangePassword', async () => {
    mockFetch(Response.json({ ...me, permissions: [], mustChangePassword: true }))
    const store = useAuthStore()

    await store.loadUser()

    expect(store.mustChangePassword).toBe(true)
    expect(store.can('users.manage')).toBe(false)
  })

  describe('changePassword', () => {
    const request = { currentPassword: 'Old-Password-1!', newPassword: 'New-Password-2!' }

    it('logs out and leaves a notice for the login page on success', async () => {
      const fetchMock = mockFetch(Response.json(me), noContent())
      const store = useAuthStore()
      await store.loadUser()

      const result = await store.changePassword(request)

      expect(result).toEqual({ ok: true })
      expect(store.isLoggedIn).toBe(false)
      const init = fetchMock.mock.calls[1]![1] as RequestInit
      expect(JSON.parse(init.body as string)).toEqual(request)
      expect(store.takeNotice()).toBe('password-changed')
      expect(store.takeNotice()).toBeNull()
    })

    it('returns the field errors of a 400 and stays logged in', async () => {
      mockFetch(
        Response.json(me),
        Response.json(
          {
            title: 'One or more validation errors occurred.',
            errors: { NewPassword: ['Zu kurz.', 'Ziffer fehlt.'] },
          },
          { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      )
      const store = useAuthStore()
      await store.loadUser()

      const result = await store.changePassword(request)

      expect(result).toEqual({
        ok: false,
        reason: 'invalid',
        errors: { currentPassword: [], newPassword: ['Zu kurz.', 'Ziffer fehlt.'] },
      })
      expect(store.isLoggedIn).toBe(true)
    })

    it('logs out with the lock notice when the backend locked the account', async () => {
      mockFetch(
        Response.json(me),
        Response.json(
          { title: 'Konto gesperrt', status: 401 },
          { status: 401, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      )
      const store = useAuthStore()
      await store.loadUser()

      const result = await store.changePassword(request)

      expect(result).toEqual({ ok: false, reason: 'session-ended', locked: true })
      expect(store.isLoggedIn).toBe(false)
      expect(store.takeNotice()).toBe('account-locked')
    })

    it('logs out with the expiry notice on a plain 401', async () => {
      mockFetch(Response.json(me), new Response(null, { status: 401 }))
      const store = useAuthStore()
      await store.loadUser()

      await store.changePassword(request)

      expect(store.takeNotice()).toBe('session-ended')
    })
  })
})
