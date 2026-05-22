import type { ComputedRef } from 'vue'
import type { AccessDecision } from '~/core/auth/useAccess'

// Access decision for the student read-path. Unlike a single-permission
// useAccess({ can: 'students.read' }), this accepts ANY student read scope
// (students.read / students.read.own / students.read.children) so scoped
// (parent/student) users can reach the list + detail pages — the backend
// narrows the rows they actually receive. Mirrors the useAccess shape so pages
// can use access.allowed / access.reason + describeAccessDenial unchanged.
const READ_PERMISSIONS = ['students.read', 'students.read.own', 'students.read.children']

export function useStudentsReadAccess(): ComputedRef<AccessDecision> {
  const { data: session } = useSchoolSession()
  const feature = useFeature('feature:students')
  const checks = READ_PERMISSIONS.map(p => useCan(p))

  return computed<AccessDecision>(() => {
    if (!session.value) {
      return { allowed: false, reason: 'no-session' }
    }
    if (!feature.value) {
      return { allowed: false, reason: 'feature-disabled' }
    }
    if (checks.some(c => c.value)) {
      return { allowed: true, reason: null }
    }
    return { allowed: false, reason: 'no-permission' }
  })
}
