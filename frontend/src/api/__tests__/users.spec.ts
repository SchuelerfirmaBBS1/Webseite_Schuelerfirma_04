import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { ForbiddenError, SessionExpiredError } from '../http'
import { createUser, listUsers, resetPassword, updateUser } from '../users'

const problem = (status: number, body: object) =>
  Response.json(body, { status, headers: { 'Content-Type': 'application/problem+json' } })

function mockFetch(response: Response) {
  const fetchMock = vi.fn().mockResolvedValue(response)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

describe('api/users', () => {
  beforeEach(() => {
    document.cookie = 'XSRF-TOKEN=test-token; path=/'
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/'
  })

  it('loads the users', async () => {
    mockFetch(Response.json([{ userId: 1, username: 'admin' }]))

    expect(await listUsers()).toEqual([{ userId: 1, username: 'admin' }])
  })

  it('throws SessionExpiredError on 401 and ForbiddenError on 403', async () => {
    mockFetch(new Response(null, { status: 401 }))
    await expect(listUsers()).rejects.toBeInstanceOf(SessionExpiredError)

    mockFetch(new Response(null, { status: 403 }))
    await expect(createUser({ username: 'max', email: 'max@example.org', roleId: 2 })).rejects.toBeInstanceOf(
      ForbiddenError,
    )
  })

  it('returns the created user with the temporary password', async () => {
    const fetchMock = mockFetch(
      Response.json({ user: { userId: 2, username: 'max' }, temporaryPassword: 'Tmp-Pass-123!' }, { status: 201 }),
    )

    const result = await createUser({ username: 'max', email: 'max@example.org', roleId: 2 })

    expect(result).toEqual({
      ok: true,
      value: { user: { userId: 2, username: 'max' }, temporaryPassword: 'Tmp-Pass-123!' },
    })
    const init = fetchMock.mock.calls[0]![1] as RequestInit
    expect(init.method).toBe('POST')
    expect(new Headers(init.headers).get('X-XSRF-TOKEN')).toBe('test-token')
  })

  it('sends the username trimmed and in lower case', async () => {
    const fetchMock = mockFetch(
      Response.json({ user: { userId: 2, username: 'max.muster' }, temporaryPassword: 'Tmp-Pass-123!' }, { status: 201 }),
    )

    await createUser({ username: ' Max.Muster ', email: 'max@example.org', roleId: 2 })

    const body = JSON.parse((fetchMock.mock.calls[0]![1] as RequestInit).body as string)
    expect(body).toEqual({ username: 'max.muster', email: 'max@example.org', roleId: 2 })
  })

  it('maps field errors to the camelCase request fields', async () => {
    mockFetch(problem(400, { errors: { Username: ['Ungültig.'], '$.roleId': ['Fehlt.'] } }))

    const result = await createUser({ username: 'X', email: 'max@example.org', roleId: 0 })

    expect(result).toEqual({
      ok: false,
      reason: 'invalid',
      errors: { username: ['Ungültig.'], roleId: ['Fehlt.'] },
    })
  })

  it('passes on the German message of a 409', async () => {
    mockFetch(problem(409, { title: 'Nicht möglich', detail: 'Der Benutzername ist schon vergeben.' }))

    const result = await createUser({ username: 'max', email: 'max@example.org', roleId: 2 })

    expect(result).toEqual({ ok: false, reason: 'conflict', message: 'Der Benutzername ist schon vergeben.' })
  })

  it('reports a user that no longer exists', async () => {
    mockFetch(new Response(null, { status: 404 }))

    expect(await updateUser(9, { email: 'a@example.org', roleId: 2, isActive: true })).toEqual({
      ok: false,
      reason: 'not-found',
    })
  })

  it('posts the password reset to the user', async () => {
    const fetchMock = mockFetch(Response.json({ temporaryPassword: 'Tmp-Pass-123!', endedSessions: 1 }))

    const result = await resetPassword(5)

    expect(fetchMock.mock.calls[0]![0]).toBe('/api/admin/users/5/reset-password')
    expect(result).toEqual({ ok: true, value: { temporaryPassword: 'Tmp-Pass-123!', endedSessions: 1 } })
  })
})
