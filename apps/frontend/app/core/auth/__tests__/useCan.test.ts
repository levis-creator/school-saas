// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport } from '@nuxt/test-utils/runtime'
import { ref, type Ref } from 'vue'
import type { SchoolSession } from '~/features/auth/domain/types'

// useCan reads from useSchoolSession().data. We mock useSchoolSession so the
// test focuses on useCan's permission-resolution logic, not the full
// cookie/session chain.
const sessionRef: Ref<SchoolSession | null> = ref(null)

mockNuxtImport('useSchoolSession', () => {
  return () => ({ data: sessionRef })
})

function makeSession(overrides: Partial<SchoolSession> = {}): SchoolSession {
  return {
    expiresAt: new Date(Date.now() + 15 * 60 * 1000).toISOString(),
    schoolId: 's_1',
    userId: 'u_1',
    roleSlug: 'teacher',
    permissions: [],
    features: [],
    impersonating: false,
    ...overrides
  }
}

// Imported AFTER the mock is declared so the auto-import resolution picks up
// the mocked useSchoolSession.
const { useCan, useHasRole } = await import('../useCan')

describe('useCan', () => {
  it('returns false when no session is active', () => {
    sessionRef.value = null
    expect(useCan('students.read').value).toBe(false)
  })

  it('returns true when the session carries the permission', () => {
    sessionRef.value = makeSession({ permissions: ['students.read'] })
    expect(useCan('students.read').value).toBe(true)
  })

  it('returns false when the session does not carry the permission', () => {
    sessionRef.value = makeSession({ permissions: ['attendance.read'] })
    expect(useCan('students.write').value).toBe(false)
  })

  it('school_owner bypasses every permission check (mirrors backend PermissionHandler)', () => {
    sessionRef.value = makeSession({ roleSlug: 'school_owner', permissions: [] })
    expect(useCan('students.write').value).toBe(true)
    expect(useCan('any.permission.code').value).toBe(true)
  })

  it('tolerates a session without a permissions array', () => {
    sessionRef.value = makeSession({ permissions: undefined })
    expect(useCan('students.read').value).toBe(false)
  })
})

describe('useHasRole', () => {
  it('returns false with no session', () => {
    sessionRef.value = null
    expect(useHasRole('school_owner').value).toBe(false)
  })

  it('matches the active role slug exactly', () => {
    sessionRef.value = makeSession({ roleSlug: 'bursar' })
    expect(useHasRole('bursar').value).toBe(true)
    expect(useHasRole('school_owner').value).toBe(false)
  })
})
