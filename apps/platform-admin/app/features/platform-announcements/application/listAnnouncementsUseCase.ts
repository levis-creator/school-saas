import type { Announcement } from '~/features/platform-announcements/domain/types'
import type { AnnouncementsGateway, ListAnnouncementsParams } from '~/features/platform-announcements/application/ports'

export type ListAnnouncementsUseCase = (params?: ListAnnouncementsParams) => Promise<Announcement[]>

export function createListAnnouncementsUseCase(gateway: AnnouncementsGateway): ListAnnouncementsUseCase {
  return (params = {}) => gateway.list(params)
}
