// Mirrors backend Soma.Modules.Identity.Entities.SubscriptionStatus.
// Numeric — ASP.NET defaults serialize enums as integers. Keep ordering in
// sync with the C# enum.
export const SubscriptionStatus = {
  Trial: 0,
  Active: 1,
  PastDue: 2,
  Cancelled: 3,
  Suspended: 4
} as const

export type SubscriptionStatus = typeof SubscriptionStatus[keyof typeof SubscriptionStatus]

export function subscriptionStatusLabel(status: SubscriptionStatus): string {
  switch (status) {
    case SubscriptionStatus.Trial: return 'Trial'
    case SubscriptionStatus.Active: return 'Active'
    case SubscriptionStatus.PastDue: return 'Past due'
    case SubscriptionStatus.Cancelled: return 'Cancelled'
    case SubscriptionStatus.Suspended: return 'Suspended'
    default: return 'Unknown'
  }
}

// Mirrors backend SubscriptionStateDto — what `GET /billing/subscription`
// returns for the current school.
export interface SubscriptionState {
  subscriptionId: string
  tierSlug: string
  tierName: string
  monthlyPriceKes: number
  status: SubscriptionStatus
  startedAt: string
  currentPeriodEndsAt: string | null
  features: string[]
}

// Mirrors backend Soma.Modules.Identity.Dtos.Public.SubscriptionTierDto —
// what `GET /public/pricing` returns. Public (no auth required), so the
// upgrade page can render even if the user's session is borderline.
export interface PublicTier {
  slug: string
  name: string
  monthlyPriceKes: number
  features: string[]
  sortOrder: number
  isActive: boolean
  maxStudents: number | null
  maxStaff: number | null
}

export interface ChangeTierInput {
  targetTierSlug: string
}
