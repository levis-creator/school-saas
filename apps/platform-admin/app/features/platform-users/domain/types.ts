// Backend serializes UserStatus as integer (per ASP.NET enum default).
// Keep numeric values aligned with Soma.Modules.Identity.Entities.UserStatus.
export const UserStatus = {
  PendingVerification: 0,
  Active: 1,
  Disabled: 2
} as const

export type UserStatus = typeof UserStatus[keyof typeof UserStatus]

export type PlatformRoleSlug
  = | 'super_admin'
    | 'support_agent'
    | 'billing_manager'
    | 'technical_admin'
    | 'content_manager'

export const PLATFORM_ROLES: ReadonlyArray<{ slug: PlatformRoleSlug, label: string }> = [
  { slug: 'super_admin', label: 'Super admin' },
  { slug: 'support_agent', label: 'Support agent' },
  { slug: 'billing_manager', label: 'Billing manager' },
  { slug: 'technical_admin', label: 'Technical admin' },
  { slug: 'content_manager', label: 'Content manager' }
]

const ROLE_LABEL_BY_SLUG = Object.fromEntries(
  PLATFORM_ROLES.map(r => [r.slug, r.label])
) as Record<PlatformRoleSlug, string>

export function platformRoleLabel(slug: string): string {
  return ROLE_LABEL_BY_SLUG[slug as PlatformRoleSlug] ?? slug
}

export interface PlatformOperator {
  id: string
  email: string
  firstName: string
  lastName: string
  roleSlug: PlatformRoleSlug
  status: UserStatus
  createdAt: string
}

export interface Paginated<T> {
  items: T[]
  page: number
  pageSize: number
  total: number
}
