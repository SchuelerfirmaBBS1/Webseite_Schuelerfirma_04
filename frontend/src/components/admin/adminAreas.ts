import type { RouteLocationRaw } from 'vue-router'
import { CalendarDays, Images, Inbox, Package, Settings, Users, type LucideIcon } from '@lucide/vue'

/** One management area of the admin panel, shown in the sidebar and as a dashboard tile. */
export interface AdminArea {
  id: string
  title: string
  /** One sentence for the dashboard tile */
  description: string
  icon: LucideIcon
  /** The area is shown if the user has at least one of these (names from backend Permissions.cs) */
  permissions: string[]
  /** Page of the area; without it the area is not built yet and shows "Kommt bald" */
  to?: RouteLocationRaw
}

/** All areas in menu order. Add a new area here; sidebar and dashboard pick it up. */
export const adminAreas: AdminArea[] = [
  {
    id: 'events',
    title: 'Termine',
    description: 'Messen, Verkaufstage und Aktionen anlegen und ändern.',
    icon: CalendarDays,
    permissions: ['events.create', 'events.update', 'events.delete'],
  },
  {
    id: 'images',
    title: 'Bilder',
    description: 'Fotos für Termine, Archiv und Produkte hochladen.',
    icon: Images,
    permissions: ['images.upload', 'images.update', 'images.delete'],
  },
  {
    id: 'products',
    title: 'Produkte',
    description: 'Produkte aus Print, Handwerk und Bite pflegen.',
    icon: Package,
    // Every product role has products.read (backend appsettings), which the page needs
    permissions: ['products.read', 'products.manage', 'products.toggle-price-visibility'],
    to: { name: 'admin-products' },
  },
  {
    id: 'contact-requests',
    title: 'Kontaktanfragen',
    description: 'Nachrichten aus dem Kontaktformular lesen und bearbeiten.',
    icon: Inbox,
    permissions: ['contact-requests.read'],
  },
  {
    id: 'settings',
    title: 'Einstellungen',
    description: 'Empfänger-Adresse für Kontaktanfragen und weitere Einstellungen.',
    icon: Settings,
    permissions: ['settings.manage'],
  },
  {
    id: 'users',
    title: 'Benutzer',
    description: 'Team-Konten anlegen, Rollen vergeben, Passwörter zurücksetzen.',
    icon: Users,
    permissions: ['users.manage'],
    to: { name: 'admin-users' },
  },
]

/**
 * Areas the user may see, given a permission check (usually `auth.can`).
 * Only hides UI; the backend checks every request itself.
 */
export function visibleAreas(can: (permission: string) => boolean): AdminArea[] {
  return adminAreas.filter((area) => area.permissions.some(can))
}
