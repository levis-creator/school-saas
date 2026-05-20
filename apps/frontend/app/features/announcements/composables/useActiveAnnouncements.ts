import { createHttpAnnouncementsGateway } from '~/features/announcements/infrastructure/httpAnnouncementsGateway'
import { createListActiveAnnouncementsUseCase } from '~/features/announcements/application/listActiveAnnouncementsUseCase'

// Read-through to the currently-active public announcements for this
// subdomain. Lazy useAsyncData with client-only mounting — the SSR pass
// wouldn't see any session/announcement state worth caching.
export function useActiveAnnouncements() {
  const gateway = createHttpAnnouncementsGateway()
  const listActive = createListActiveAnnouncementsUseCase(gateway)
  return useAsyncData('active-announcements', () => listActive(), { server: false })
}
