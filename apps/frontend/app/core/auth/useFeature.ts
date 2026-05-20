import type { ComputedRef } from 'vue'

// Companion to useCan: "is this feature enabled for the current school session?".
// Mirrors the backend feature-override behaviour — school_owner bypasses the
// feature gate just like permission checks (see useCan), otherwise the feature
// code must be present in session.features (populated from the JWT / /me payload).
//
// SchoolSession.features may be absent on legacy impersonation cookies — treat
// that as "no features on". The contract is "if it's listed, it's on; if it's
// not, it's off (unless school_owner)". Callers that don't care about feature
// gating can omit the feature argument from useAccess.
const SCHOOL_OWNER_SLUG = 'school_owner'

export function useFeature(feature: string): ComputedRef<boolean> {
  const { data: session } = useSchoolSession()
  return computed(() => {
    const s = session.value
    if (!s) return false
    if (s.roleSlug === SCHOOL_OWNER_SLUG) return true
    return s.features?.includes(feature) ?? false
  })
}
