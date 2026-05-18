import type { Announcement } from '~/features/platform-announcements/domain/types'
import type { AnnouncementInput, AnnouncementsGateway } from '~/features/platform-announcements/application/ports'
import { InvalidScheduleError, MissingAnnouncementMessageError } from '~/features/platform-announcements/domain/errors'

export type CreateAnnouncementUseCase = (input: AnnouncementInput) => Promise<Announcement>

// Mirrors backend SystemAnnouncementsService.Validate: empty/whitespace
// message fails fast, end-before-start schedule fails fast. Trimming the
// message client-side keeps the wire payload aligned with how it's stored.
export function createCreateAnnouncementUseCase(gateway: AnnouncementsGateway): CreateAnnouncementUseCase {
  return async (input) => {
    const message = input.message.trim()
    if (message.length === 0) {
      throw new MissingAnnouncementMessageError()
    }
    if (input.endsAt !== null && new Date(input.endsAt).getTime() <= new Date(input.startsAt).getTime()) {
      throw new InvalidScheduleError()
    }
    return await gateway.create({ ...input, message })
  }
}
