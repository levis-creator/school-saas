// Mirrors backend Soma.Modules.Identity.Entities.SubscriptionStatus — serialised
// as an integer by ASP.NET defaults. Order matters; keep aligned with the C# enum.
export const SubscriptionStatus = {
  Trial: 0,
  Active: 1,
  PastDue: 2,
  Cancelled: 3,
  Suspended: 4
} as const

export type SubscriptionStatus = typeof SubscriptionStatus[keyof typeof SubscriptionStatus]

const STATUS_LABELS: Record<SubscriptionStatus, string> = {
  [SubscriptionStatus.Trial]: 'Trial',
  [SubscriptionStatus.Active]: 'Active',
  [SubscriptionStatus.PastDue]: 'Past due',
  [SubscriptionStatus.Cancelled]: 'Cancelled',
  [SubscriptionStatus.Suspended]: 'Suspended'
}

export function subscriptionStatusLabel(status: SubscriptionStatus): string {
  return STATUS_LABELS[status] ?? 'Unknown'
}

// Mirrors backend PlatformSubscriptionDto.
export interface PlatformSubscription {
  id: string
  schoolId: string
  schoolSubdomain: string
  schoolName: string
  tierSlug: string
  tierName: string
  monthlyPriceKes: number
  status: SubscriptionStatus
  startedAt: string
  currentPeriodEndsAt: string | null
  cancelledAt: string | null
  // Backend joins this in. Open + Overdue both count.
  openInvoicesCount: number
}

// Mirrors backend PlatformSchoolSubscriptionDto — the bundled response for
// the school-detail Subscription tab.
export interface SchoolSubscriptionBundle {
  subscription: PlatformSubscription
  recentInvoices: SchoolRecentInvoice[]
}

// Trimmed invoice shape — only fields the school-detail tab renders inline.
// Mirrors the per-school slice of the same PlatformInvoiceDto shape, but
// declared here to keep platform-subscriptions free of a cross-feature import.
export interface SchoolRecentInvoice {
  id: string
  tierSlug: string
  amountKes: number
  billingPeriodStart: string
  billingPeriodEnd: string
  dueDate: string
  status: number
  paidAt: string | null
  mpesaReceiptNumber: string | null
}

// Mirrors backend SubscriptionTierDto.
export interface SubscriptionTier {
  id: string
  slug: string
  name: string
  monthlyPriceKes: number
  features: string[]
  isActive: boolean
}
