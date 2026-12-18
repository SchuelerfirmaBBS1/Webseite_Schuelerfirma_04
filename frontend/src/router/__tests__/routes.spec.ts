import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import router from '../index'
import { useAuthStore } from '@/stores/auth'

const me = {
  userId: 1,
  username: 'admin',
  email: 'admin@example.org',
  role: 'Admin',
  permissions: ['users.manage'],
  mustChangePassword: false,
}

/** Answers GET /api/auth/me with the given user, or 401 for null. */
function mockMe(user: typeof me | null) {
  vi.stubGlobal(
    'fetch',
    vi.fn().mockImplementation(async () =>
      user ? Response.json(user) : new Response(null, { status: 401 }),
    ),
  )
}

describe('router', () => {
  it('registers the styleguide in development (tests run with import.meta.env.DEV = true)', () => {
    expect(import.meta.env.DEV).toBe(true)
    expect(router.hasRoute('styleguide')).toBe(true)
  })

  it('names the page in the browser tab, the front page with the site name only', async () => {
    setActivePinia(createPinia())
    await router.push('/termine')
    expect(document.title).toBe('Termine – PRINT&BITE')
    await router.push('/')
    expect(document.title).toBe('PRINT&BITE – Schülerunternehmen der BBS I Lüneburg')
  })

  it('serves the about page at /ueber-uns, outside the admin shell', () => {
    const route = router.resolve('/ueber-uns')
    expect(route.name).toBe('ueber-uns')
    expect(route.meta.requiresAuth).toBeUndefined()
    expect(route.meta.adminShell).toBeUndefined()
  })

  it('serves the product page publicly', () => {
    const route = router.resolve('/produkte')
    expect(route.name).toBe('produkte')
    expect(route.meta.requiresAuth).toBeUndefined()
    expect(route.meta.adminShell).toBeUndefined()
  })

  it('serves the contact page at /kontakt, outside the admin shell', () => {
    const route = router.resolve('/kontakt')
    expect(route.name).toBe('kontakt')
    expect(route.meta.requiresAuth).toBeUndefined()
    expect(route.meta.adminShell).toBeUndefined()
  })

  it('serves the legal pages publicly, outside the admin shell', () => {
    for (const name of ['impressum', 'datenschutz']) {
      const route = router.resolve(`/${name}`)
      expect(route.name).toBe(name)
      expect(route.meta.requiresAuth).toBeUndefined()
      expect(route.meta.adminShell).toBeUndefined()
    }
  })

  it('keeps the admin area behind requiresAuth', () => {
    // resolve() merges the meta of parent routes, as the guard sees it
    for (const path of ['/admin', '/admin/passwort-aendern']) {
      expect(router.resolve(path).meta.requiresAuth).toBe(true)
    }
  })

  it('renders dashboard and password page inside the admin shell, the login outside', () => {
    expect(router.resolve('/admin').name).toBe('admin')
    expect(router.resolve('/admin').meta.adminShell).toBe(true)
    expect(router.resolve('/admin/passwort-aendern').name).toBe('admin-change-password')
    expect(router.resolve('/admin/passwort-aendern').meta.adminShell).toBe(true)
    expect(router.resolve('/admin/login').meta.adminShell).toBeUndefined()
  })

  describe('guard', () => {
    beforeEach(async () => {
      setActivePinia(createPinia())
      // Start every test from a public page, so the next push is a real navigation
      await router.push('/')
    })

    afterEach(() => {
      vi.unstubAllGlobals()
    })

    it('sends logged-out users to the login with a redirect back', async () => {
      mockMe(null)

      await router.push('/admin')

      expect(router.currentRoute.value.name).toBe('admin-login')
      expect(router.currentRoute.value.query.redirect).toBe('/admin')
    })

    it('lets logged-in users into the admin area', async () => {
      mockMe(me)

      await router.push('/admin')

      expect(router.currentRoute.value.name).toBe('admin')
    })

    it('forces users with a temporary password to the change-password page', async () => {
      mockMe({ ...me, permissions: [], mustChangePassword: true })

      await router.push('/admin')

      expect(router.currentRoute.value.name).toBe('admin-change-password')
    })

    it('lets users change their password voluntarily', async () => {
      mockMe(me)

      await router.push('/admin/passwort-aendern')

      expect(router.currentRoute.value.name).toBe('admin-change-password')
    })

    it('sends users without the page permission to the dashboard', async () => {
      mockMe({ ...me, permissions: ['events.create'] })

      await router.push('/admin/benutzer')

      expect(router.currentRoute.value.name).toBe('admin')
    })

    it('opens the user management with users.manage', async () => {
      mockMe(me)

      await router.push('/admin/benutzer')

      expect(router.currentRoute.value.name).toBe('admin-users')
    })

    it('opens the login page without waiting for the session check', async () => {
      // An unreachable backend can leave the request open; the navigation must not hang on it
      const fetchMock = vi.fn().mockReturnValue(new Promise(() => {}))
      vi.stubGlobal('fetch', fetchMock)

      await router.push('/admin/login')

      expect(router.currentRoute.value.name).toBe('admin-login')
      expect(fetchMock).not.toHaveBeenCalled()
    })

    it('sends users known to be logged in away from the login page', async () => {
      mockMe(me)
      await useAuthStore().loadUser()

      await router.push('/admin/login')

      expect(router.currentRoute.value.name).toBe('admin')
    })
  })
})
