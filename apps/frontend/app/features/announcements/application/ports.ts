import type { PublicAnnouncement } from '~/features/announcements/domain/types'

export interface AnnouncementsGateway {
  listActive(): Promise<PublicAnnouncement[]>
}
