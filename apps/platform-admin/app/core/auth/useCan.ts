import type { ComputedRef } from 'vue'
import type { PlatformRoleSlug } from '~/features/auth/domain/types'

// MUST mirror backend Soma.Infrastructure.Auth.PlatformPermissionHandler:
// super_admin bypasses every permission check. Diverging here would strip the
// super_admin UI while the backend allows the action — confusing UX bug.
export function useCan(permission: string): ComputedRef<boolean> {
  const { session } = useAuth()
  return computed(() => {
    const s = session.value
    if (!s) return false
    if (s.roleSlug === 'super_admin') return true
    return s.permissions.includes(permission)
  })
}

export function useHasRole(slug: PlatformRoleSlug): ComputedRef<boolean> {
  const { session } = useAuth()
  return computed(() => session.value?.roleSlug === slug)
}
