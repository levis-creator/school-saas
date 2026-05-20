import type { ComputedRef } from 'vue'

// MUST mirror backend Soma.Infrastructure.Auth.PermissionHandler:
// school_owner bypasses every permission check. Diverging here would strip
// the school_owner UI while the backend allows the action — confusing UX bug.
const SCHOOL_OWNER_SLUG = 'school_owner'

export function useCan(permission: string): ComputedRef<boolean> {
  const { data: session } = useSchoolSession()
  return computed(() => {
    const s = session.value
    if (!s) return false
    if (s.roleSlug === SCHOOL_OWNER_SLUG) return true
    return s.permissions?.includes(permission) ?? false
  })
}

export function useHasRole(slug: string): ComputedRef<boolean> {
  const { data: session } = useSchoolSession()
  return computed(() => session.value?.roleSlug === slug)
}
