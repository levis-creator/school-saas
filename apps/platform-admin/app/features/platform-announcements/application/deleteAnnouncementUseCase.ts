import type { AnnouncementsGateway } from '~/features/platform-announcements/application/ports'

export type DeleteAnnouncementUseCase = (id: string) => Promise<void>

export function createDeleteAnnouncementUseCase(gateway: AnnouncementsGateway): DeleteAnnouncementUseCase {
  return id => gateway.delete(id)
}
