// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport } from '@nuxt/test-utils/runtime'
import { ref, type Ref } from 'vue'
import type { PlatformSession } from '~/features/auth/domain/types'

// useCan reads from useAuth().session. We mock useAuth so the test focuses on
// useCan's permission-resolution logic, not the full cookie/auth chain (which
// is covered by useAuth.test.ts).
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

// Imported AFTER the mock is declared so the auto-import resolution picks up
// the mocked useAuth.
const { useCan, useHasRole } = await import('../useCan')

describe('useCan', () => {
  it('returns false when no session is active', () => {
    sessionRef.value = null
    expect(useCan('platform.schools.read').value).toBe(false)
  })

  it('returns true when the session carries the permission', () => {
    sessionRef.value = makeSession({ permissions: ['platform.schools.read'] })
    expect(useCan('platform.schools.read').value).toBe(true)
  })

  it('returns false when the session does not carry the permission', () => {
    sessionRef.value = makeSession({ permissions: ['platform.audit.read'] })
    expect(useCan('platform.schools.write').value).toBe(false)
  })

  it('super_admin bypasses every permission check (mirrors backend PlatformPermissionHandler)', () => {
    sessionRef.value = makeSession({ roleSlug: 'super_admin', permissions: [] })
    expect(useCan('platform.schools.write').value).toBe(true)
    expect(useCan('any.permission.code').value).toBe(true)
  })
})

describe('useHasRole', () => {
  it('returns false with no session', () => {
    sessionRef.value = null
    expect(useHasRole('super_admin').value).toBe(false)
  })

  it('matches the active role slug exactly', () => {
    sessionRef.value = makeSession({ roleSlug: 'billing_manager' })
    expect(useHasRole('billing_manager').value).toBe(true)
    expect(useHasRole('super_admin').value).toBe(false)
  })
})
