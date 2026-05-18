import { describe, expect, it } from 'vitest'
import type { PlatformSession } from '~/features/auth/domain/types'
import { decideRoute } from '../auth.global'

// `decideRoute` is the pure decision core extracted from the global middleware
// so we can exercise every branch without spinning up Nuxt's router. All side
// effects (navigateTo) live in the defineNuxtRouteMiddleware wrapper.

function session(overrides: Partial<PlatformSession> = {}): PlatformSession {
  return {
    accessToken: 'tok',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    roleSlug: 'support_agent',
    permissions: [],
    features: [],
    ...overrides
  }
}

describe('decideRoute', () => {
  it('redirects an authed user away from /login', () => {
    const decision = decideRoute(
      { path: '/login', fullPath: '/login', isPublic: true },
      session(),
      true
    )
    expect(decision).toEqual({ kind: 'redirectHome' })
  })

  it('allows public routes when not authed', () => {
    const decision = decideRoute(
      { path: '/login', fullPath: '/login', isPublic: true },
      null,
      false
    )
    expect(decision).toEqual({ kind: 'allow' })
  })

  it('redirects unauthed user to /login with the current path as redirect', () => {
    const decision = decideRoute(
      { path: '/schools', fullPath: '/schools?page=2', isPublic: false },
      null,
      false
    )
    expect(decision).toEqual({ kind: 'redirectLogin', redirect: '/schools?page=2' })
  })

  it('allows authed user on a route with no required permission', () => {
    const decision = decideRoute(
      { path: '/', fullPath: '/', isPublic: false },
      session(),
      true
    )
    expect(decision).toEqual({ kind: 'allow' })
  })

  it('allows authed user when they hold the required permission', () => {
    const decision = decideRoute(
      { path: '/schools', fullPath: '/schools', isPublic: false, requiredPermission: 'platform.schools.read' },
      session({ permissions: ['platform.schools.read'] }),
      true
    )
    expect(decision).toEqual({ kind: 'allow' })
  })

  it('redirects to /forbidden when permission is missing', () => {
    const decision = decideRoute(
      { path: '/schools', fullPath: '/schools', isPublic: false, requiredPermission: 'platform.schools.read' },
      session({ permissions: ['platform.audit.read'] }),
      true
    )
    expect(decision).toEqual({ kind: 'redirectForbidden' })
  })

  it('super_admin bypasses permission gating (mirrors backend handler + useCan)', () => {
    const decision = decideRoute(
      { path: '/schools', fullPath: '/schools', isPublic: false, requiredPermission: 'any.permission.code' },
      session({ roleSlug: 'super_admin', permissions: [] }),
      true
    )
    expect(decision).toEqual({ kind: 'allow' })
  })

  it('prefers unauthed redirect over forbidden when no session AND permission required', () => {
    const decision = decideRoute(
      { path: '/schools', fullPath: '/schools', isPublic: false, requiredPermission: 'platform.schools.read' },
      null,
      false
    )
    // Want: login-bounce, not forbidden — never reveal that the route exists
    // to someone who isn't authed yet.
    expect(decision.kind).toBe('redirectLogin')
  })
})
