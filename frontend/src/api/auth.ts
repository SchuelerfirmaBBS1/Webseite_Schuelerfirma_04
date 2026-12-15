// Client for the backend's /api/auth endpoints (AuthController).
// The session lives in an HttpOnly cookie, so the frontend never sees or stores a token.

import { apiFetch, readProblem, refreshCsrfToken, retryAfterSeconds } from './http'

export interface LoginRequest {
  username: string
  password: string
}

export interface ChangePasswordRequest {
  currentPassword: string
  newPassword: string
}

export interface MeResponse {
  userId: number
  username: string
  email: string
  role: string
  /** Permissions usable right now (alphabetical, wildcard expanded); empty while mustChangePassword is set */
  permissions: string[]
  /** A temporary password must be changed before anything else works */
  mustChangePassword: boolean
}

/** Too many attempts from this client (429); retryAfter in seconds, null if the backend sent none. */
export interface RateLimited {
  ok: false
  reason: 'rate-limited'
  retryAfter: number | null
}

export type LoginResult = { ok: true } | { ok: false; reason: 'rejected' } | RateLimited

export type ChangePasswordResult =
  | { ok: true }
  /** 400: messages per field, straight from the backend (wrong current password, policy violations, lockout) */
  | { ok: false; reason: 'invalid'; errors: { currentPassword: string[]; newPassword: string[] } }
  /** 401: the session has ended (account locked by too many wrong attempts, or no longer logged in) */
  | { ok: false; reason: 'session-ended'; locked: boolean }
  | RateLimited

/**
 * Usernames are stored in lower case (backend rule: a-z 0-9 . _ -), so users may type them in any case.
 * Every request that sends a username goes through this.
 */
export function normalizeUsername(username: string): string {
  return username.trim().toLowerCase()
}

/** Error messages of one field; ModelState keys may come PascalCase or camelCase. */
function fieldErrors(errors: Record<string, string[]> | undefined, field: string): string[] {
  if (!errors) {
    return []
  }
  const key = Object.keys(errors).find((name) => name.toLowerCase() === field.toLowerCase())
  return key ? errors[key] ?? [] : []
}

/**
 * Logs in. Always fetches a fresh CSRF token first, because the token belongs to the identity.
 * @throws on network errors and unexpected statuses
 */
export async function login(request: LoginRequest): Promise<LoginResult> {
  await refreshCsrfToken()
  const response = await apiFetch('/api/auth/login', {
    method: 'POST',
    json: { ...request, username: normalizeUsername(request.username) },
  })

  if (response.ok) {
    return { ok: true }
  }
  // 401: wrong credentials, locked or deactivated account (always the same answer). 400: empty or too long input.
  if (response.status === 401 || response.status === 400) {
    return { ok: false, reason: 'rejected' }
  }
  if (response.status === 429) {
    return { ok: false, reason: 'rate-limited', retryAfter: retryAfterSeconds(response) }
  }
  throw new Error(`Login failed with status ${response.status}`)
}

export async function logout(): Promise<void> {
  const response = await apiFetch('/api/auth/logout', { method: 'POST' })

  // 401 means the session had already ended, which is the goal anyway.
  if (!response.ok && response.status !== 401) {
    throw new Error(`Logout failed with status ${response.status}`)
  }
}

/** Returns the logged-in user, or null if there is no valid session. */
export async function fetchMe(): Promise<MeResponse | null> {
  const response = await apiFetch('/api/auth/me')

  if (response.status === 401) {
    return null
  }
  if (!response.ok) {
    throw new Error(`Loading the current user failed with status ${response.status}`)
  }
  return (await response.json()) as MeResponse
}

/**
 * Changes the password of the logged-in user. On success the backend ends all sessions of the user,
 * including this one, so the user has to log in again.
 * @throws on network errors and unexpected statuses
 */
export async function changePassword(request: ChangePasswordRequest): Promise<ChangePasswordResult> {
  const response = await apiFetch('/api/auth/change-password', { method: 'POST', json: request })

  if (response.ok) {
    return { ok: true }
  }
  if (response.status === 400) {
    const problem = await readProblem(response)
    return {
      ok: false,
      reason: 'invalid',
      errors: {
        currentPassword: fieldErrors(problem?.errors, 'currentPassword'),
        newPassword: fieldErrors(problem?.errors, 'newPassword'),
      },
    }
  }
  if (response.status === 401) {
    const problem = await readProblem(response)
    return { ok: false, reason: 'session-ended', locked: problem?.title === 'Konto gesperrt' }
  }
  if (response.status === 429) {
    return { ok: false, reason: 'rate-limited', retryAfter: retryAfterSeconds(response) }
  }
  throw new Error(`Changing the password failed with status ${response.status}`)
}
