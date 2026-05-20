import type { ComputedRef } from 'vue'

// Companion to useCan: "is this feature enabled for the current session?".
// Mirrors the backend feature-override behavior — super_admin bypasses the
// feature gate just like permission checks, otherwise the feature code must
// be present in session.features (populated from the JWT / /me payload).
//
// PlatformSession.features may be empty in the current build — that's fine,
// the contract is "if it's listed, it's on; if it's not, it's off (unless
// super_admin)". Callers that don't care about feature gating can omit the
// feature argument from useAccess.
export function useFeature(feature: string): ComputedRef<boolean> {
  const { session } = useAuth()
  return computed(() => {
    const s = session.value
    if (!s) return false
    if (s.roleSlug === 'super_admin') return true
    return s.features.includes(feature)
  })
}
