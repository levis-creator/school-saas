import type { AuthGateway } from '~/features/auth/application/ports'
import type { PlatformMe, PlatformSession } from '~/features/auth/domain/types'
import {
  AuthServiceUnavailableError,
  InvalidCredentialsError
} from '~/features/auth/domain/errors'

// The Nuxt server route returns the session shape directly (the refresh token
// is stripped and stored in an httpOnly cookie by the server before the
// response leaves the Nuxt process).
type ServerLoginResponse = PlatformSession

function extractStatus(err: unknown): number | undefined {
  return (err as { statusCode?: number })?.statusCode
    ?? (err as { status?: number })?.status
    ?? (err as { data?: { statusCode?: number } })?.data?.statusCode
}

// login + logout go through Nuxt server routes (cookie-handling); me() goes
// directly to the backend with the Bearer header — getBearerToken supplies the
// current token from the session store at call time (not construction time, so
// the gateway works regardless of when the user authenticated).
export function createHttpAuthGateway(
  getBearerToken?: () => string | undefined
): AuthGateway {
  return {
    async login(email, password) {
      try {
        return await $fetch<ServerLoginResponse>('/api/auth/login', {
          method: 'POST',
          body: { email, password }
        })
      } catch (err: unknown) {
        const status = extractStatus(err)
        if (status === 401 || status === 400) {
          throw new InvalidCredentialsError()
        }
        throw new AuthServiceUnavailableError()
      }
    },
    async logout() {
      await $fetch('/api/auth/logout', { method: 'POST' })
    },
    async me() {
      const token = getBearerToken?.()
      if (!token) {
        throw new Error('createHttpAuthGateway.me: no active session token')
      }
      const { public: publicConfig } = useRuntimeConfig()
      return await $fetch<PlatformMe>('/platform/me', {
        baseURL: publicConfig.apiBase,
        headers: { Authorization: `Bearer ${token}` }
      })
    }
  }
}
