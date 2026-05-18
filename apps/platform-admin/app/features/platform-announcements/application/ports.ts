import type { Announcement, AnnouncementAudience, AnnouncementSeverity } from '~/features/platform-announcements/domain/types'

export interface ListAnnouncementsParams {
  audience?: AnnouncementAudience
  severity?: AnnouncementSeverity
}

export interface AnnouncementInput {
  severity: AnnouncementSeverity
  audience: AnnouncementAudience
  message: string
  startsAt: string
  endsAt: string | null
  isActive: boolean
}

export interface AnnouncementsGateway {
  list(params: ListAnnouncementsParams): Promise<Announcement[]>
  create(input: AnnouncementInput): Promise<Announcement>
  update(id: string, input: AnnouncementInput): Promise<Announcement>
  delete(id: string): Promise<void>
}
