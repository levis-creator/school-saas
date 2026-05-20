// Mirrors backend Soma.Modules.Identity.Entities.SchoolStatus — serialized
// as integer by ASP.NET defaults. Order matters; keep aligned with the C# enum.
export const SchoolStatus = {
  PendingVerification: 0,
  Active: 1,
  Suspended: 2,
  Closed: 3
} as const

export type SchoolStatus = typeof SchoolStatus[keyof typeof SchoolStatus]

const STATUS_LABELS: Record<SchoolStatus, string> = {
  [SchoolStatus.PendingVerification]: 'Pending verification',
  [SchoolStatus.Active]: 'Active',
  [SchoolStatus.Suspended]: 'Suspended',
  [SchoolStatus.Closed]: 'Closed'
}

export function schoolStatusLabel(status: SchoolStatus): string {
  return STATUS_LABELS[status] ?? 'Unknown'
}

// Mirrors backend PlatformSchoolDto.
export interface PlatformSchool {
  id: string
  subdomain: string
  name: string
  status: SchoolStatus
  tierSlug: string
  createdAt: string
}

// Mirrors backend Soma.Common.Subdomains.SubdomainAvailabilityReason. Numeric
// because ASP.NET serializes enums as integers by default — keep ordering in
// sync with the C# enum.
export const SubdomainAvailabilityReason = {
  Available: 0,
  InvalidFormat: 1,
  Reserved: 2,
  Taken: 3
} as const

export type SubdomainAvailabilityReason
  = typeof SubdomainAvailabilityReason[keyof typeof SubdomainAvailabilityReason]

export interface SubdomainAvailability {
  subdomain: string
  available: boolean
  reason: SubdomainAvailabilityReason | null
}

// Mirrors backend CreatePlatformSchoolDto. Optional fields stay nullable so
// the wizard can skip them.
export interface CreateSchoolInput {
  subdomain: string
  schoolName: string
  tierSlug: string
  ownerEmail: string
  ownerFirstName: string
  ownerLastName: string
  brandPrimaryColor?: string | null
  notes?: string | null
}

// Mirrors backend CreatePlatformSchoolResponseDto.
export interface CreateSchoolResponse {
  schoolId: string
  subdomain: string
  ownerEmail: string
  dashboardUrl: string
  inviteUrl: string
}

// Mirrors backend ResendInviteResponseDto.
export interface ResendInviteResponse {
  schoolId: string
  subdomain: string
  ownerEmail: string
  inviteUrl: string
}
