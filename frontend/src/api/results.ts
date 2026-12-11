// Shared interpretation of admin API responses (users, products, ...).
// 401/403 throw SessionExpiredError/ForbiddenError (handled by useAdminErrors).

import { assertAuthorized, readProblem } from './http'

/** Messages per field, keys in camelCase like the request fields (e.g. username, categoryId). */
export type FieldErrors = Record<string, string[]>

/** Outcome of a changing request; unexpected statuses throw. */
export type MutationResult<T> =
  | { ok: true; value: T }
  /** 400: invalid input, messages at the fields */
  | { ok: false; reason: 'invalid'; errors: FieldErrors }
  /** 409: refused by a rule (e.g. name taken, category not empty); German message from the backend */
  | { ok: false; reason: 'conflict'; message: string }
  /** 404: the resource no longer exists */
  | { ok: false; reason: 'not-found' }

/** "Username" or "$.username" -> "username" */
function fieldKey(key: string): string {
  const name = key.startsWith('$.') ? key.slice(2) : key
  return name.charAt(0).toLowerCase() + name.slice(1)
}

export async function readJson<T>(response: Response, what: string): Promise<T> {
  assertAuthorized(response)
  if (!response.ok) {
    throw new Error(`${what} failed with status ${response.status}`)
  }
  return (await response.json()) as T
}

export async function mutation<T>(response: Response, what: string): Promise<MutationResult<T>> {
  assertAuthorized(response)
  if (response.ok) {
    // 204 (delete, price visibility) has no body
    const value = response.status === 204 ? undefined : await response.json()
    return { ok: true, value: value as T }
  }
  if (response.status === 400) {
    const problem = await readProblem(response)
    const errors: FieldErrors = {}
    for (const [key, messages] of Object.entries(problem?.errors ?? {})) {
      errors[fieldKey(key)] = messages
    }
    return { ok: false, reason: 'invalid', errors }
  }
  if (response.status === 409) {
    const problem = await readProblem(response)
    return {
      ok: false,
      reason: 'conflict',
      message: problem?.detail ?? 'Diese Änderung ist nicht möglich.',
    }
  }
  if (response.status === 404) {
    return { ok: false, reason: 'not-found' }
  }
  throw new Error(`${what} failed with status ${response.status}`)
}
