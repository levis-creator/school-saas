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

const { useFeature } = await import('../useFeature')

describe('useFeature', () => {
  it('returns false when no session is active', () => {
    sessionRef.value = null
    expect(useFeature('feature:report_cards_pdf').value).toBe(false)
  })

  it('returns true when the session lists the feature', () => {
    sessionRef.value = makeSession({ features: ['feature:report_cards_pdf'] })
    expect(useFeature('feature:report_cards_pdf').value).toBe(true)
  })

  it('returns false when the session does not list the feature', () => {
    sessionRef.value = makeSession({ features: ['feature:other'] })
    expect(useFeature('feature:report_cards_pdf').value).toBe(false)
  })

  it('tolerates a session without a features array', () => {
    sessionRef.value = makeSession({ features: undefined })
    expect(useFeature('feature:report_cards_pdf').value).toBe(false)
  })

  it('school_owner bypasses the feature check (mirrors backend FeatureHandler)', () => {
    sessionRef.value = makeSession({ roleSlug: 'school_owner', features: [] })
    expect(useFeature('feature:report_cards_pdf').value).toBe(true)
    expect(useFeature('any.feature').value).toBe(true)
  })
})
