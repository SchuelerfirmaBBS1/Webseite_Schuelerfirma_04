import { ref, computed } from 'vue'
import { defineStore } from 'pinia'
import * as authApi from '@/api/auth'
import type { ChangePasswordRequest, LoginRequest, MeResponse } from '@/api/auth'

/** One-time message for the login page after the session ended on purpose or by force. */
export type LoginNotice = 'password-changed' | 'account-locked' | 'session-ended'

export const useAuthStore = defineStore('auth', () => {
  const user = ref<MeResponse | null>(null)
  // Whether the session has been checked against the backend since the page was loaded
  const loaded = ref(false)
  const notice = ref<LoginNotice | null>(null)

  const isLoggedIn = computed(() => user.value !== null)
  const mustChangePassword = computed(() => user.value?.mustChangePassword ?? false)

  /**
   * Whether the user may use a permission (e.g. 'users.manage'). Only for showing or hiding UI;
   * the backend checks every request itself. Never decide by role name.
   */
  function can(permission: string): boolean {
    return user.value?.permissions.includes(permission) ?? false
  }

  // Running /me request, shared so parallel callers (router guard, login page) wait for the same one
  let pendingLoad: Promise<void> | null = null

  /** Checks the session against the backend. Concurrent calls share one request. */
  function loadUser(): Promise<void> {
    pendingLoad ??= authApi
      .fetchMe()
      .then((me) => {
        user.value = me
        loaded.value = true
      })
      .finally(() => {
        pendingLoad = null
      })
    return pendingLoad
  }

  async function login(request: LoginRequest): Promise<authApi.LoginResult> {
    const result = await authApi.login(request)
    if (result.ok) {
      notice.value = null
      await loadUser()
    }
    return result
  }

  async function logout() {
    await authApi.logout()
    user.value = null
  }

  /** On success (and when the backend ended the session) the user is logged out everywhere. */
  async function changePassword(
    request: ChangePasswordRequest,
  ): Promise<authApi.ChangePasswordResult> {
    const result = await authApi.changePassword(request)
    if (result.ok) {
      user.value = null
      notice.value = 'password-changed'
    } else if (result.reason === 'session-ended') {
      user.value = null
      notice.value = result.locked ? 'account-locked' : 'session-ended'
    }
    return result
  }

  /** The backend answered 401 to an admin request: forget the user locally, the login page explains why. */
  function expireSession() {
    user.value = null
    notice.value = 'session-ended'
  }

  /** Returns the pending login notice once and clears it. */
  function takeNotice(): LoginNotice | null {
    const current = notice.value
    notice.value = null
    return current
  }

  return {
    user,
    loaded,
    notice,
    isLoggedIn,
    mustChangePassword,
    can,
    loadUser,
    login,
    logout,
    changePassword,
    expireSession,
    takeNotice,
  }
})
