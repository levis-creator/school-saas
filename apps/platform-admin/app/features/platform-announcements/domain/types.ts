// Mirrors backend Soma.Modules.Platform.Entities.AnnouncementSeverity.
// Stored as string in Postgres (HasConversion<string>()) so the wire format
// is the enum name verbatim.
export type AnnouncementSeverity = 'Info' | 'Warning' | 'Error'

export const ANNOUNCEMENT_SEVERITIES: ReadonlyArray<{ value: AnnouncementSeverity, label: string }> = [
  { value: 'Info', label: 'Info' },
  { value: 'Warning', label: 'Warning' },
  { value: 'Error', label: 'Error' }
]

// Mirrors backend Soma.Modules.Platform.Entities.AnnouncementAudience.
export type AnnouncementAudience = 'All' | 'Schools' | 'Admins'

export const ANNOUNCEMENT_AUDIENCES: ReadonlyArray<{ value: AnnouncementAudience, label: string, description: string }> = [
  { value: 'All', label: 'All', description: 'Admin app + every school dashboard' },
  { value: 'Schools', label: 'Schools only', description: 'School dashboards only' },
  { value: 'Admins', label: 'Admins only', description: 'Platform admin operators only (never public)' }
]

// Mirrors backend Soma.Modules.Platform.Dtos.AnnouncementDto.
export interface Announcement {
  id: string
  severity: AnnouncementSeverity
  audience: AnnouncementAudience
  message: string
  startsAt: string
  endsAt: string | null
  isActive: boolean
  createdAt: string
  updatedAt: string | null
}
