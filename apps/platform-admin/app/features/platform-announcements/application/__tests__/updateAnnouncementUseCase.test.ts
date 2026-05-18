import { describe, expect, it, vi } from 'vitest'
import type { AnnouncementsGateway } from '../ports'
import { InvalidScheduleError, MissingAnnouncementMessageError } from '~/features/platform-announcements/domain/errors'
import { createUpdateAnnouncementUseCase } from '../updateAnnouncementUseCase'

function gateway(overrides: Partial<AnnouncementsGateway> = {}): AnnouncementsGateway {
  return {
    list: vi.fn(),
    create: vi.fn(),
    update: vi.fn().mockImplementation((_id, input) => Promise.resolve({
      id: 'ann_1', createdAt: '2026-05-13T10:00:00Z', updatedAt: '2026-05-13T11:00:00Z', ...input
    })),
    delete: vi.fn(),
    ...overrides
  }
}

describe('updateAnnouncementUseCase', () => {
  it('rejects an empty message', async () => {
    const gw = gateway()
    const update = createUpdateAnnouncementUseCase(gw)
    await expect(update('ann_1', {
      severity: 'Info', audience: 'Schools', message: '', startsAt: '2026-05-13T10:00:00Z', endsAt: null, isActive: true
    })).rejects.toBeInstanceOf(MissingAnnouncementMessageError)
    expect(gw.update).not.toHaveBeenCalled()
  })

  it('rejects invalid schedule', async () => {
    const gw = gateway()
    const update = createUpdateAnnouncementUseCase(gw)
    await expect(update('ann_1', {
      severity: 'Info', audience: 'Schools', message: 'x',
      startsAt: '2026-05-13T10:00:00Z', endsAt: '2026-05-13T09:00:00Z', isActive: true
    })).rejects.toBeInstanceOf(InvalidScheduleError)
  })

  it('forwards id + trimmed input on happy path', async () => {
    const gw = gateway()
    const update = createUpdateAnnouncementUseCase(gw)
    await update('ann_42', {
      severity: 'Error', audience: 'All', message: '  urgent  ',
      startsAt: '2026-05-13T10:00:00Z', endsAt: '2026-05-13T12:00:00Z', isActive: true
    })
    expect(gw.update).toHaveBeenCalledWith('ann_42', {
      severity: 'Error', audience: 'All', message: 'urgent',
      startsAt: '2026-05-13T10:00:00Z', endsAt: '2026-05-13T12:00:00Z', isActive: true
    })
  })
})
