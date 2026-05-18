// @vitest-environment nuxt
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest'
import type { PlatformSession } from '~/features/auth/domain/types'
import { useAuth } from '../useAuth'

// Integration test for the composition root: stubs the network ($fetch) but
// exercises the real cookie store + real use cases + real composable wiring.

const fetchMock = vi.fn()

beforeAll(() => {
  vi.stubGlobal('$fetch', fetchMock)
})

function makeSession(overrides: Partial<PlatformSession> = {}): PlatformSession {
  return {
    accessToken: 'tok-abc',
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    roleSlug: 'super_admin',
    permissions: [],
    features: [],
    ...overrides
  }
}

describe('useAuth (composition root)', () => {
  beforeEach(async () => {
    fetchMock.mockReset()
    fetchMock.mockResolvedValueOnce(null)
    await useAuth().logout()
    fetchMock.mockReset()
  })

  afterEach(() => {
    fetchMock.mockReset()
  })

  it('starts unauthenticated', () => {
    const { isAuthenticated, session } = useAuth()
    expect(isAuthenticated.value).toBe(false)
    expect(session.value).toBeNull()
  })

  it('login() persists the session and flips isAuthenticated', async () => {
    fetchMock.mockResolvedValueOnce(makeSession({
      permissions: ['platform.schools.read']
    }))

    const { login, isAuthenticated, session } = useAuth()
    await login('admin@soma.co.ke', 'hunter2')

    expect(fetchMock).toHaveBeenCalledWith('/api/auth/login', {
      method: 'POST',
      body: { email: 'admin@soma.co.ke', password: 'hunter2' }
    })
    expect(session.value?.accessToken).toBe('tok-abc')
    expect(session.value?.roleSlug).toBe('super_admin')
    expect(session.value?.permissions).toEqual(['platform.schools.read'])
    expect(isAuthenticated.value).toBe(true)
  })

  it('isAuthenticated is false once the token is expired', async () => {
    fetchMock.mockResolvedValueOnce(makeSession({
      expiresAt: new Date(Date.now() - 1000).toISOString()
    }))

    const { login, isAuthenticated } = useAuth()
    await login('admin@soma.co.ke', 'hunter2')
    expect(isAuthenticated.value).toBe(false)
  })

  it('login() maps a 401 to InvalidCredentialsError', async () => {
    fetchMock.mockRejectedValueOnce(Object.assign(new Error('Unauthorized'), { statusCode: 401 }))

    const { login, session } = useAuth()
    const err = await login('admin@soma.co.ke', 'wrong').catch(e => e)
    expect(err?.name).toBe('InvalidCredentialsError')
    expect(session.value).toBeNull()
  })

  it('login() maps a non-401 transport error to AuthServiceUnavailableError', async () => {
    fetchMock.mockRejectedValueOnce(Object.assign(new Error('Bad gateway'), { statusCode: 502 }))

    const { login } = useAuth()
    const err = await login('admin@soma.co.ke', 'hunter2').catch(e => e)
    expect(err?.name).toBe('AuthServiceUnavailableError')
  })

  it('logout() clears the session and calls the server route', async () => {
    fetchMock.mockResolvedValueOnce(makeSession())
    fetchMock.mockResolvedValueOnce(null)

    const { login, logout, isAuthenticated, session } = useAuth()
    await login('admin@soma.co.ke', 'hunter2')
    expect(isAuthenticated.value).toBe(true)

    await logout()
    expect(fetchMock).toHaveBeenLastCalledWith('/api/auth/logout', { method: 'POST' })
    expect(session.value).toBeNull()
    expect(isAuthenticated.value).toBe(false)
  })

  it('logout() still clears state when the server route fails', async () => {
    fetchMock.mockResolvedValueOnce(makeSession())
    fetchMock.mockRejectedValueOnce(new Error('network down'))

    const { login, logout, session } = useAuth()
    await login('admin@soma.co.ke', 'hunter2')
    await logout()
    expect(session.value).toBeNull()
  })

  it('authHeaders() returns Bearer header when authenticated', async () => {
    fetchMock.mockResolvedValueOnce(makeSession({ accessToken: 'tok-xyz' }))
    const { login, authHeaders } = useAuth()
    await login('admin@soma.co.ke', 'hunter2')
    expect(authHeaders()).toEqual({ Authorization: 'Bearer tok-xyz' })
  })

  it('authHeaders() returns empty object when not authenticated', () => {
    const { authHeaders } = useAuth()
    expect(authHeaders()).toEqual({})
  })
})
