// Mirrors backend Soma.Modules.Platform.Dtos.PublicAnnouncementDto. The
// projection deliberately omits audience + isActive (server filters those).
export type AnnouncementSeverity = 'Info' | 'Warning' | 'Error'

export interface PublicAnnouncement {
  id: string
  severity: AnnouncementSeverity
  message: string
  startsAt: string
  endsAt: string | null
}
