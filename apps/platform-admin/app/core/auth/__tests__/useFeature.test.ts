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

const { useFeature } = await import('../useFeature')

describe('useFeature', () => {
  it('returns false when no session is active', () => {
    sessionRef.value = null
    expect(useFeature('feature:reports').value).toBe(false)
  })

  it('returns true when the session lists the feature', () => {
    sessionRef.value = makeSession({ features: ['feature:reports'] })
    expect(useFeature('feature:reports').value).toBe(true)
  })

  it('returns false when the session does not list the feature', () => {
    sessionRef.value = makeSession({ features: ['feature:other'] })
    expect(useFeature('feature:reports').value).toBe(false)
  })

  it('super_admin bypasses the feature check', () => {
    sessionRef.value = makeSession({ roleSlug: 'super_admin', features: [] })
    expect(useFeature('feature:reports').value).toBe(true)
    expect(useFeature('any.feature').value).toBe(true)
  })
})
