// Shared fetch wrapper for the backend API. Handles the CSRF token the backend requires on every
// POST, PUT, PATCH and DELETE (see README "CSRF-Schutz: Hinweise fürs Frontend").

export const CSRF_COOKIE = 'XSRF-TOKEN'
export const CSRF_HEADER = 'X-XSRF-TOKEN'

/** Title of the 400 the backend sends for a missing or invalid CSRF token (CsrfValidationFilter). */
const CSRF_PROBLEM_TITLE = 'Sicherheitstoken fehlt oder ist ungültig'

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS', 'TRACE'])

/** Requests fail after this long instead of hanging (an unreachable backend can leave the connection open). */
export const REQUEST_TIMEOUT_MS = 10_000

/** The caller's abort signal (if any) combined with the request timeout. */
function withTimeout(signal: AbortSignal | null | undefined, ms = REQUEST_TIMEOUT_MS): AbortSignal {
  const timeout = AbortSignal.timeout(ms)
  return signal ? AbortSignal.any([signal, timeout]) : timeout
}

/** RFC 9457 problem details as the backend sends them (ValidationProblemDetails adds `errors`). */
export interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

/** Thrown when the backend still rejects the CSRF token after one refresh and retry. */
export class CsrfError extends Error {
  constructor() {
    super('The backend rejected the CSRF token')
    this.name = 'CsrfError'
  }
}

/** 401 from an endpoint that needs a login: the session has ended (expired, logged out elsewhere, deactivated). */
export class SessionExpiredError extends Error {
  constructor() {
    super('The session has ended')
    this.name = 'SessionExpiredError'
  }
}

/** 403: logged in, but the role lacks the permission (or a temporary password must be changed first). */
export class ForbiddenError extends Error {
  constructor() {
    super('Missing permission')
    this.name = 'ForbiddenError'
  }
}

/**
 * Throws SessionExpiredError on 401 and ForbiddenError on 403. For admin endpoints, whose callers
 * handle both centrally (useAdminErrors); /api/auth interprets these statuses itself.
 */
export function assertAuthorized(response: Response): void {
  if (response.status === 401) {
    throw new SessionExpiredError()
  }
  if (response.status === 403) {
    throw new ForbiddenError()
  }
}

export interface ApiRequestInit extends Omit<RequestInit, 'body'> {
  /** Sent as JSON body with the matching Content-Type */
  json?: unknown
  /** Sent as multipart/form-data (file uploads); the browser sets the Content-Type with its boundary */
  form?: FormData
  /** Own time limit instead of REQUEST_TIMEOUT_MS, e.g. for large uploads */
  timeoutMs?: number
}

/** Current value of the CSRF cookie. Read fresh for every request, never cached (the token changes on login/logout). */
export function readCsrfToken(): string | null {
  for (const part of document.cookie.split(';')) {
    const [name, ...value] = part.trim().split('=')
    if (name === CSRF_COOKIE) {
      return decodeURIComponent(value.join('='))
    }
  }
  return null
}

/** Asks the backend for a new CSRF token; it arrives as the XSRF-TOKEN cookie. */
export async function refreshCsrfToken(): Promise<void> {
  const response = await fetch('/api/auth/csrf', { signal: withTimeout(null) })
  if (!response.ok) {
    throw new Error(`Loading the CSRF token failed with status ${response.status}`)
  }
}

/** Parses a problem details body; null if the response has none. */
export async function readProblem(response: Response): Promise<ProblemDetails | null> {
  const type = response.headers.get('Content-Type') ?? ''
  if (!type.includes('json')) {
    return null
  }
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return null
  }
}

/** Seconds from the Retry-After header of a 429, or null if missing or not a number. */
export function retryAfterSeconds(response: Response): number | null {
  const value = Number.parseInt(response.headers.get('Retry-After') ?? '', 10)
  return Number.isFinite(value) && value >= 0 ? value : null
}

async function isCsrfRejection(response: Response): Promise<boolean> {
  if (response.status !== 400) {
    return false
  }
  const problem = await readProblem(response.clone())
  return problem?.title === CSRF_PROBLEM_TITLE
}

function send(path: string, init: ApiRequestInit, method: string): Promise<Response> {
  const { json, form, timeoutMs, headers: initHeaders, signal, ...rest } = init
  const headers = new Headers(initHeaders)

  if (json !== undefined) {
    headers.set('Content-Type', 'application/json')
  }
  if (!SAFE_METHODS.has(method)) {
    const token = readCsrfToken()
    if (token) {
      headers.set(CSRF_HEADER, token)
    }
  }

  return fetch(path, {
    ...rest,
    method,
    headers,
    signal: withTimeout(signal, timeoutMs),
    body: json === undefined ? form : JSON.stringify(json),
  })
}

/**
 * fetch for the backend API. For writing requests it sends the CSRF token (fetching one first if the
 * cookie is missing) and, if the backend rejects the token (e.g. the session expired meanwhile),
 * gets a new one and retries once. Returns the response for every status; callers interpret it.
 * @throws CsrfError if the token is still rejected after the retry
 */
export async function apiFetch(path: string, init: ApiRequestInit = {}): Promise<Response> {
  const method = (init.method ?? 'GET').toUpperCase()

  if (SAFE_METHODS.has(method)) {
    return send(path, init, method)
  }

  if (!readCsrfToken()) {
    await refreshCsrfToken()
  }

  const response = await send(path, init, method)
  if (!(await isCsrfRejection(response))) {
    return response
  }

  await refreshCsrfToken()
  const retried = await send(path, init, method)
  if (await isCsrfRejection(retried)) {
    throw new CsrfError()
  }
  return retried
}
