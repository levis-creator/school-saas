import type { ComputedRef } from 'vue'

// Why three distinct deny reasons (instead of one boolean): the calling UI
// surfaces a tooltip explaining *why* an action is unavailable. "Feature
// disabled" needs different copy than "You don't have permission".
export type AccessDenialReason = 'no-session' | 'feature-disabled' | 'no-permission'

export interface AccessDecision {
  allowed: boolean
  reason: AccessDenialReason | null
}

export interface AccessRequirement {
  can?: string
  feature?: string
}

// Feature is checked before permission so the reason reflects the more
// "structural" denial first. Rationale: if the feature is off for the school,
// telling the user "you don't have permission" is misleading — granting the
// permission wouldn't help.
//
// With no `can` and no `feature`, access is implicitly allowed. Callers using
// useAccess inside a guard primitive can omit both to render unconditionally
// (e.g. an AccessButton wrapping a navigation control that doesn't need a
// check yet but might later).
export function useAccess(requirement: AccessRequirement): ComputedRef<AccessDecision> {
  const { data: session } = useSchoolSession()
  return computed<AccessDecision>(() => {
    if (!session.value) {
      return { allowed: false, reason: 'no-session' }
    }

    if (requirement.feature && !useFeature(requirement.feature).value) {
      return { allowed: false, reason: 'feature-disabled' }
    }

    if (requirement.can && !useCan(requirement.can).value) {
      return { allowed: false, reason: 'no-permission' }
    }

    return { allowed: true, reason: null }
  })
}

// Stable copy for tooltips/error states. Kept here (rather than inlined in
// each consumer) so it stays consistent and i18n-able from a single place.
export function describeAccessDenial(reason: AccessDenialReason): string {
  switch (reason) {
    case 'no-session':
      return 'Sign in to use this action.'
    case 'feature-disabled':
      return 'This feature is turned off.'
    case 'no-permission':
      return 'You don\'t have permission to do this.'
  }
}
