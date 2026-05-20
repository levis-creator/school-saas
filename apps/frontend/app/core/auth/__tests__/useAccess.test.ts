// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mockNuxtImport } from '@nuxt/test-utils/runtime'
import { ref, type Ref } from 'vue'
import type { SchoolSession } from '~/features/auth/domain/types'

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

// Import AFTER the mock so useAccess picks up the mocked useSchoolSession
// indirectly via useCan / useFeature (which read the same session ref).
const { useAccess, describeAccessDenial } = await import('../useAccess')

describe('useAccess', () => {
  it('denies with no-session when not signed in', () => {
    sessionRef.value = null
    expect(useAccess({ can: 'students.write' }).value).toEqual({
      allowed: false,
      reason: 'no-session'
    })
  })

  it('allows when both permission and feature gate pass', () => {
    sessionRef.value = makeSession({
      permissions: ['students.write'],
      features: ['feature:report_cards_pdf']
    })
    expect(useAccess({ can: 'students.write', feature: 'feature:report_cards_pdf' }).value).toEqual({
      allowed: true,
      reason: null
    })
  })

  it('denies with feature-disabled when feature gate fails (even if permission would pass)', () => {
    sessionRef.value = makeSession({
      permissions: ['students.write'],
      features: []
    })
    expect(useAccess({ can: 'students.write', feature: 'feature:report_cards_pdf' }).value).toEqual({
      allowed: false,
      reason: 'feature-disabled'
    })
  })

  it('denies with no-permission when permission gate fails and no feature is required', () => {
    sessionRef.value = makeSession({ permissions: [] })
    expect(useAccess({ can: 'students.write' }).value).toEqual({
      allowed: false,
      reason: 'no-permission'
    })
  })

  it('allows unconditionally when neither can nor feature are specified', () => {
    sessionRef.value = makeSession()
    expect(useAccess({}).value).toEqual({ allowed: true, reason: null })
  })

  it('school_owner bypasses both permission and feature gates', () => {
    sessionRef.value = makeSession({
      roleSlug: 'school_owner',
      permissions: [],
      features: []
    })
    expect(useAccess({ can: 'students.anything', feature: 'feature:anything' }).value).toEqual({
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
