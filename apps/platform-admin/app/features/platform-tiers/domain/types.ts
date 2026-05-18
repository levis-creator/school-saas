// Mirrors backend Soma.Modules.Platform.Dtos.PlatformTierDto. The pricing page
// and the create-subscription dialog already use the narrower
// platform-subscriptions/SubscriptionTier type — this richer shape is for the
// admin catalog view and is intentionally a separate file so the two features
// stay free of cross-imports.
export interface PlatformTier {
  id: string
  slug: string
  name: string
  monthlyPriceKes: number
  features: string[]
  sortOrder: number
  isActive: boolean
  // null on either field means "unlimited" for that dimension. Both are
  // enforced server-side at student / staff creation + reactivation.
  maxStudents: number | null
  maxStaff: number | null
  // Live count of schools attached to this tier (Trial + Active + PastDue).
  // Drives the deactivate-with-attached-schools warning UI.
  schoolsCount: number
}

export interface CreateTierInput {
  slug: string
  name: string
  monthlyPriceKes: number
  features: string[]
  sortOrder: number
  isActive: boolean
  maxStudents: number | null
  maxStaff: number | null
}

// Slug is immutable post-create, so the update DTO omits it.
export interface UpdateTierInput {
  name: string
  monthlyPriceKes: number
  features: string[]
  sortOrder: number
  maxStudents: number | null
  maxStaff: number | null
}

// One entry per code in SomaFeatureRegistry — drives the switch-list in the
// tier editor. Label is server-humanised so the UI stays naive.
export interface FeatureCatalogEntry {
  code: string
  label: string
}
