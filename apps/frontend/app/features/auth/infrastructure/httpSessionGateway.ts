import type { SchoolMe, SchoolSession } from '~/features/auth/domain/types'
import type { SessionGateway } from '~/features/auth/application/ports'
import {
  AuthServiceUnavailableError,
  InvalidCredentialsError,
  SchoolNotResolvedError
} from '~/features/auth/domain/errors'

// Talks to the same-origin Nuxt server routes (not the Soma backend directly).
// The server holds the httpOnly cookie; this gateway is the client's only way
// to learn what's in it or change it.
//
// /me hits the backend through the same-origin /api/proxy/* fan-out so the
// server can attach the bearer from the cookie and ofetch sees same-origin.
export function createHttpSessionGateway(): SessionGateway {
  return {
    async get() {
      return await $fetch<SchoolSession | null>('/api/session')
    },
    async login(email, password) {
      try {
        return await $fetch<SchoolSession>('/api/auth/login', {
          method: 'POST',
          body: { email, password }
        })
      } catch (err: unknown) {
        const status = extractStatus(err)
        if (status === 401) throw new InvalidCredentialsError()
        if (status === 400) throw new SchoolNotResolvedError()
        throw new AuthServiceUnavailableError()
      }
    },
    async logout() {
      await $fetch('/api/auth/logout', { method: 'POST' })
    },
    async end() {
      return await $fetch<{ redirectUrl: string }>('/api/session', { method: 'DELETE' })
    },
    async me() {
      // Backend MeController uses snake_case for school_id / role_slug; the
      // proxy forwards bytes verbatim. Map at the boundary so the domain
      // model stays camelCase.
      const raw = await $fetch<{
        sub: string
        school_id: string
        role_slug: string
        permissions: string[]
        features: string[]
      }>('/api/proxy/me')
      return {
        sub: raw.sub,
        schoolId: raw.school_id,
        roleSlug: raw.role_slug,
        permissions: raw.permissions ?? [],
        features: raw.features ?? []
      }
    }
  }
}

function extractStatus(err: unknown): number | undefined {
  return (err as { statusCode?: number })?.statusCode
    ?? (err as { status?: number })?.status
    ?? (err as { data?: { statusCode?: number } })?.data?.statusCode
}
