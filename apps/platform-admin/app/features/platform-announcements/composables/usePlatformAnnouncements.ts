import type { Ref } from 'vue'
import type { AnnouncementInput, ListAnnouncementsParams } from '~/features/platform-announcements/application/ports'
import { createHttpAnnouncementsGateway } from '~/features/platform-announcements/infrastructure/httpAnnouncementsGateway'
import { createListAnnouncementsUseCase } from '~/features/platform-announcements/application/listAnnouncementsUseCase'
import { createCreateAnnouncementUseCase } from '~/features/platform-announcements/application/createAnnouncementUseCase'
import { createUpdateAnnouncementUseCase } from '~/features/platform-announcements/application/updateAnnouncementUseCase'
import { createDeleteAnnouncementUseCase } from '~/features/platform-announcements/application/deleteAnnouncementUseCase'

export function usePlatformAnnouncements(params?: Ref<ListAnnouncementsParams>) {
  const api = useApi()
  const gateway = createHttpAnnouncementsGateway(api)
  const list = createListAnnouncementsUseCase(gateway)
  const createOne = createCreateAnnouncementUseCase(gateway)
  const updateOne = createUpdateAnnouncementUseCase(gateway)
  const deleteOne = createDeleteAnnouncementUseCase(gateway)

  const safeParams = params ?? ref<ListAnnouncementsParams>({})

  const query = useAsyncData(
    'platform-announcements',
    () => list(safeParams.value),
    { server: false, watch: [safeParams] }
  )

  async function createAnnouncement(input: AnnouncementInput) {
    const created = await createOne(input)
    await query.refresh()
    return created
  }

  async function updateAnnouncement(id: string, input: AnnouncementInput) {
    const updated = await updateOne(id, input)
    await query.refresh()
    return updated
  }

  async function deleteAnnouncement(id: string) {
    await deleteOne(id)
    await query.refresh()
  }

  return {
    ...query,
    createAnnouncement,
    updateAnnouncement,
    deleteAnnouncement
  }
}
