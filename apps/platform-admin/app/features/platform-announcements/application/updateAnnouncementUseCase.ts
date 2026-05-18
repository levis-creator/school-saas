import type { Announcement } from '~/features/platform-announcements/domain/types'
import type { AnnouncementInput, AnnouncementsGateway } from '~/features/platform-announcements/application/ports'
import { InvalidScheduleError, MissingAnnouncementMessageError } from '~/features/platform-announcements/domain/errors'

export type UpdateAnnouncementUseCase = (id: string, input: AnnouncementInput) => Promise<Announcement>

export function createUpdateAnnouncementUseCase(gateway: AnnouncementsGateway): UpdateAnnouncementUseCase {
  return async (id, input) => {
    const message = input.message.trim()
    if (message.length === 0) {
      throw new MissingAnnouncementMessageError()
    }
    if (input.endsAt !== null && new Date(input.endsAt).getTime() <= new Date(input.startsAt).getTime()) {
      throw new InvalidScheduleError()
    }
    return await gateway.update(id, { ...input, message })
  }
}
