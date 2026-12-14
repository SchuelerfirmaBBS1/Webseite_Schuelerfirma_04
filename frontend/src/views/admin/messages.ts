// UI texts shared by the admin entry pages (login, change password)

/** Message for a 429 from the backend; retryAfter in seconds from the Retry-After header. */
export function rateLimitMessage(retryAfter: number | null): string {
  if (retryAfter === null || retryAfter <= 0) {
    return 'Zu viele Versuche. Bitte warte kurz und versuche es dann erneut.'
  }
  if (retryAfter === 1) {
    return 'Zu viele Versuche. Bitte versuche es in einer Sekunde erneut.'
  }
  return `Zu viele Versuche. Bitte versuche es in ${retryAfter} Sekunden erneut.`
}
