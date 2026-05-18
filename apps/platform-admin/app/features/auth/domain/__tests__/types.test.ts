import { describe, expect, it } from 'vitest'
import { isSessionActive, type PlatformSession } from '../types'

function session(overrides: Partial<PlatformSession> = {}): PlatformSession {
  return {
    accessToken: 'tok',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    roleSlug: 'super_admin',
    permissions: [],
    features: [],
    ...overrides
  }
}

describe('isSessionActive', () => {
  it('returns false when session is null', () => {
    expect(isSessionActive(null)).toBe(false)
  })

  it('returns false when accessToken is missing', () => {
    expect(isSessionActive(session({ accessToken: '' }))).toBe(false)
  })

  it('returns false when expiresAt is in the past', () => {
    const past = session({ expiresAt: new Date(Date.now() - 1).toISOString() })
    expect(isSessionActive(past)).toBe(false)
  })

  it('returns true when expiresAt is in the future', () => {
    const fresh = session({ expiresAt: new Date(Date.now() + 60_000).toISOString() })
    expect(isSessionActive(fresh)).toBe(true)
  })

  it('uses the provided clock when comparing', () => {
    const s = session({ expiresAt: '2026-01-01T00:00:00.000Z' })
    expect(isSessionActive(s, new Date('2025-12-31T23:59:59Z'))).toBe(true)
    expect(isSessionActive(s, new Date('2026-01-01T00:00:01Z'))).toBe(false)
  })
})
