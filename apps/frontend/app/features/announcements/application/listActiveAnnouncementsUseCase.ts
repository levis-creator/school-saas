import type { PublicAnnouncement } from '~/features/announcements/domain/types'
import type { AnnouncementsGateway } from '~/features/announcements/application/ports'

export type ListActiveAnnouncementsUseCase = () => Promise<PublicAnnouncement[]>

export function createListActiveAnnouncementsUseCase(gateway: AnnouncementsGateway): ListActiveAnnouncementsUseCase {
  return () => gateway.listActive()
}
