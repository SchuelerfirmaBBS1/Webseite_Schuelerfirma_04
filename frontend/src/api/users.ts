// Client for the user management of the backend (/api/admin/users and /api/admin/roles, UsersController).
// Needs the permission users.manage. 401/403 throw SessionExpiredError/ForbiddenError (handled by useAdminErrors).

import { apiFetch } from './http'
import { normalizeUsername } from './auth'
import { mutation, readJson, type MutationResult } from './results'

export type { FieldErrors, MutationResult } from './results'

/** A user as the admin area sees it (UserResponse). Times are ISO strings in UTC. */
export interface AdminUser {
  userId: number
  username: string
  email: string
  roleId: number
  role: string
  /** Whether the user can log in; users are never deleted, only deactivated */
  isActive: boolean
  /** The user still has a temporary password */
  mustChangePassword: boolean
  /** End of a lockout after failed logins, null if not locked */
  lockedUntil: string | null
  createdAt: string
  lastLoginAt: string | null
}

export interface Role {
  roleId: number
  name: string
  permissions: string[]
}

export interface CreateUserRequest {
  username: string
  email: string
  roleId: number
}

export interface UpdateUserRequest {
  email: string
  roleId: number
  isActive: boolean
}

export interface CreatedUser {
  user: AdminUser
  /** Shown only this once; has to be changed at the first login */
  temporaryPassword: string
}

export interface PasswordReset {
  temporaryPassword: string
  endedSessions: number
}

/** All users, ordered by user name. */
export async function listUsers(): Promise<AdminUser[]> {
  return readJson(await apiFetch('/api/admin/users'), 'Loading the users')
}

/** All roles with their permissions, for the role selection. */
export async function listRoles(): Promise<Role[]> {
  return readJson(await apiFetch('/api/admin/roles'), 'Loading the roles')
}

/** Creates a user with a temporary password that is returned only this once. */
export async function createUser(request: CreateUserRequest): Promise<MutationResult<CreatedUser>> {
  const response = await apiFetch('/api/admin/users', {
    method: 'POST',
    json: { ...request, username: normalizeUsername(request.username) },
  })
  return mutation(response, 'Creating the user')
}

/** Replaces e-mail, role and active state; a role change or deactivation ends the user's sessions. */
export async function updateUser(
  userId: number,
  request: UpdateUserRequest,
): Promise<MutationResult<AdminUser>> {
  const response = await apiFetch(`/api/admin/users/${userId}`, { method: 'PUT', json: request })
  return mutation(response, 'Updating the user')
}

/** New temporary password; lifts a lockout and ends all sessions of the user. */
export async function resetPassword(userId: number): Promise<MutationResult<PasswordReset>> {
  const response = await apiFetch(`/api/admin/users/${userId}/reset-password`, { method: 'POST' })
  return mutation(response, 'Resetting the password')
}

/** Ends all sessions of the user. */
export async function revokeSessions(userId: number): Promise<MutationResult<{ endedSessions: number }>> {
  const response = await apiFetch(`/api/admin/users/${userId}/revoke-sessions`, { method: 'POST' })
  return mutation(response, 'Ending the sessions')
}
