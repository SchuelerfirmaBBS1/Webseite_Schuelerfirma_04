import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import router from '../index'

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

  it('serves the front page at /', () => {
    expect(router.resolve('/').name).toBe('startseite')
  })

  it('keeps the admin area behind requiresAuth', () => {
    for (const name of ['admin', 'admin-change-password']) {
      const route = router.getRoutes().find((candidate) => candidate.name === name)
      expect(route?.meta.requiresAuth).toBe(true)
    }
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

    it('sends logged-in users away from the login page', async () => {
      mockMe(me)

      await router.push('/admin/login')

      expect(router.currentRoute.value.name).toBe('admin')
    })
  })
})
