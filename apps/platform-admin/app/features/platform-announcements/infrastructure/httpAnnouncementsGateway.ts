import type { ApiClient } from '~/core/http/types'
import type { Announcement } from '~/features/platform-announcements/domain/types'
import type { AnnouncementInput, AnnouncementsGateway, ListAnnouncementsParams } from '~/features/platform-announcements/application/ports'

export function createHttpAnnouncementsGateway(api: ApiClient): AnnouncementsGateway {
  return {
    async list({ audience, severity }: ListAnnouncementsParams) {
      return await api<Announcement[]>('/platform/announcements', {
        params: { audience, severity }
      })
    },
    async create(input: AnnouncementInput) {
      return await api<Announcement>('/platform/announcements', {
        method: 'POST',
        body: input
      })
    },
    async update(id: string, input: AnnouncementInput) {
      return await api<Announcement>(`/platform/announcements/${id}`, {
        method: 'PUT',
        body: input
      })
    },
    async delete(id: string) {
      await api(`/platform/announcements/${id}`, { method: 'DELETE' })
    }
  }
}
