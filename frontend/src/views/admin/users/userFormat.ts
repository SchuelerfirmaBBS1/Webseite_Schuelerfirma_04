import type { AdminUser } from '@/api/users'

const dateTime = new Intl.DateTimeFormat('de-DE', { dateStyle: 'medium', timeStyle: 'short' })
const time = new Intl.DateTimeFormat('de-DE', { timeStyle: 'short' })

/** "01.12.2026, 15:30" in the browser's time zone; the backend sends UTC. */
export function formatDateTime(iso: string): string {
  return dateTime.format(new Date(iso))
}

/** Main state of an account, most important first: deactivated, locked, temporary password, active. */
export function userStatus(user: AdminUser, now: Date = new Date()): string {
  if (!user.isActive) {
    return 'Deaktiviert'
  }
  if (user.lockedUntil && new Date(user.lockedUntil) > now) {
    return `Gesperrt bis ${time.format(new Date(user.lockedUntil))}`
  }
  if (user.mustChangePassword) {
    return 'Muss Passwort ändern'
  }
  return 'Aktiv'
}

/** Last login for tables, "noch nie" for accounts that never logged in. */
export function lastLogin(user: AdminUser): string {
  return user.lastLoginAt ? formatDateTime(user.lastLoginAt) : 'noch nie'
}
