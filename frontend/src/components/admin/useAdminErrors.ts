import { useRoute, useRouter } from 'vue-router'
import { ForbiddenError, SessionExpiredError } from '@/api/http'
import { useAuthStore } from '@/stores/auth'

/**
 * Central handling of failed admin requests, so every admin page reacts the same way:
 * an ended session leads to the login (and back here afterwards), everything else becomes
 * a German message for a BaseNotice.
 */
export function useAdminErrors() {
  const auth = useAuthStore()
  const route = useRoute()
  const router = useRouter()

  /**
   * Turns an error from an admin API call into a message. Returns null when the session ended:
   * the user is then on the way to the login page and the page should show nothing.
   */
  function messageFor(error: unknown, fallback: string): string | null {
    if (error instanceof SessionExpiredError) {
      auth.expireSession()
      void router.push({ name: 'admin-login', query: { redirect: route.fullPath } })
      return null
    }
    if (error instanceof ForbiddenError) {
      return 'Dafür fehlen dir die Rechte. Bitte wende dich an eine Person mit Admin-Rechten.'
    }
    return fallback
  }

  return { messageFor }
}
