import type { PublicAnnouncement } from '~/features/announcements/domain/types'
import type { AnnouncementsGateway } from '~/features/announcements/application/ports'

// Hits the same-origin Nuxt server proxy (/api/announcements) which in turn
// fetches /public/announcements?audience=Schools from the Soma backend.
// Going through the proxy keeps the backend URL server-side and lets us
// shape the error surface (empty array on failure instead of cascading 5xx).
export function createHttpAnnouncementsGateway(): AnnouncementsGateway {
  return {
    async listActive() {
      return await $fetch<PublicAnnouncement[]>('/api/announcements')
    }
  }
}
