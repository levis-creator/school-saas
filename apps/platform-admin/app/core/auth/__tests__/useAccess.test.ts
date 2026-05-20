// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport } from '@nuxt/test-utils/runtime'
import { ref, type Ref } from 'vue'
import type { PlatformSession } from '~/features/auth/domain/types'

const sessionRef: Ref<PlatformSession | null> = ref(null)

mockNuxtImport('useAuth', () => {
  return () => ({ session: sessionRef })
})

function makeSession(overrides: Partial<PlatformSession> = {}): PlatformSession {
  return {
    accessToken: 'tok-abc',
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    roleSlug: 'support_agent',
    permissions: [],
    features: [],
    ...overrides
  }
}

// Import AFTER the mock so useAccess picks up the mocked useAuth indirectly
// via useCan / useFeature (which read the same session ref).
const { useAccess, describeAccessDenial } = await import('../useAccess')

describe('useAccess', () => {
  it('denies with no-session when not signed in', () => {
    sessionRef.value = null
    expect(useAccess({ can: 'platform.features.write' }).value).toEqual({
      allowed: false,
      reason: 'no-session'
    })
  })

  it('allows when both permission and feature gate pass', () => {
    sessionRef.value = makeSession({
      permissions: ['platform.features.write'],
      features: ['feature:reports']
    })
    expect(useAccess({ can: 'platform.features.write', feature: 'feature:reports' }).value).toEqual({
      allowed: true,
      reason: null
    })
  })

  it('denies with feature-disabled when feature gate fails (even if permission would pass)', () => {
    sessionRef.value = makeSession({
      permissions: ['platform.features.write'],
      features: []
    })
    expect(useAccess({ can: 'platform.features.write', feature: 'feature:reports' }).value).toEqual({
      allowed: false,
      reason: 'feature-disabled'
    })
  })

  it('denies with no-permission when permission gate fails and no feature is required', () => {
    sessionRef.value = makeSession({ permissions: [] })
    expect(useAccess({ can: 'platform.features.write' }).value).toEqual({
      allowed: false,
      reason: 'no-permission'
    })
  })

  it('allows unconditionally when neither can nor feature are specified', () => {
    sessionRef.value = makeSession()
    expect(useAccess({}).value).toEqual({ allowed: true, reason: null })
  })

  it('super_admin bypasses both permission and feature gates', () => {
    sessionRef.value = makeSession({
      roleSlug: 'super_admin',
      permissions: [],
      features: []
    })
    expect(useAccess({ can: 'platform.anything', feature: 'feature:anything' }).value).toEqual({
      allowed: true,
      reason: null
    })
  })
})

describe('describeAccessDenial', () => {
  it('returns a copy string for each reason', () => {
    expect(describeAccessDenial('no-session')).toMatch(/sign in/i)
    expect(describeAccessDenial('feature-disabled')).toMatch(/turned off/i)
    expect(describeAccessDenial('no-permission')).toMatch(/permission/i)
  })
})
