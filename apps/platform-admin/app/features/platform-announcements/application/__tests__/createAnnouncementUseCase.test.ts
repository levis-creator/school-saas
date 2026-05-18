import { describe, expect, it, vi } from 'vitest'
import type { AnnouncementsGateway } from '../ports'
import type { Announcement } from '~/features/platform-announcements/domain/types'
import { InvalidScheduleError, MissingAnnouncementMessageError } from '~/features/platform-announcements/domain/errors'
import { createCreateAnnouncementUseCase } from '../createAnnouncementUseCase'

function announcement(overrides: Partial<Announcement> = {}): Announcement {
  return {
    id: 'ann_1',
    severity: 'Info',
    audience: 'Schools',
    message: 'M-Pesa is degraded',
    startsAt: '2026-05-13T10:00:00Z',
    endsAt: null,
    isActive: true,
    createdAt: '2026-05-13T10:00:00Z',
    updatedAt: null,
    ...overrides
  }
}

function gateway(overrides: Partial<AnnouncementsGateway> = {}): AnnouncementsGateway {
  return {
    list: vi.fn().mockResolvedValue([]),
    create: vi.fn().mockResolvedValue(announcement()),
    update: vi.fn(),
    delete: vi.fn(),
    ...overrides
  }
}

describe('createAnnouncementUseCase', () => {
  it('rejects an empty message without hitting the gateway', async () => {
    const gw = gateway()
    const create = createCreateAnnouncementUseCase(gw)
    await expect(create({
      severity: 'Info',
      audience: 'Schools',
      message: '',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: null,
      isActive: true
    })).rejects.toBeInstanceOf(MissingAnnouncementMessageError)
    expect(gw.create).not.toHaveBeenCalled()
  })

  it('rejects a whitespace-only message', async () => {
    const gw = gateway()
    const create = createCreateAnnouncementUseCase(gw)
    await expect(create({
      severity: 'Info',
      audience: 'Schools',
      message: '   \t  ',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: null,
      isActive: true
    })).rejects.toBeInstanceOf(MissingAnnouncementMessageError)
    expect(gw.create).not.toHaveBeenCalled()
  })

  it('rejects end-before-start schedule', async () => {
    const gw = gateway()
    const create = createCreateAnnouncementUseCase(gw)
    await expect(create({
      severity: 'Info',
      audience: 'Schools',
      message: 'something',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: '2026-05-13T09:00:00Z',
      isActive: true
    })).rejects.toBeInstanceOf(InvalidScheduleError)
    expect(gw.create).not.toHaveBeenCalled()
  })

  it('rejects end-equals-start schedule', async () => {
    const gw = gateway()
    const create = createCreateAnnouncementUseCase(gw)
    await expect(create({
      severity: 'Info',
      audience: 'Schools',
      message: 'x',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: '2026-05-13T10:00:00Z',
      isActive: true
    })).rejects.toBeInstanceOf(InvalidScheduleError)
  })

  it('trims the message and forwards to the gateway on the happy path', async () => {
    const gw = gateway()
    const create = createCreateAnnouncementUseCase(gw)
    await create({
      severity: 'Warning',
      audience: 'All',
      message: '  hello  ',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: null,
      isActive: false
    })
    expect(gw.create).toHaveBeenCalledWith({
      severity: 'Warning',
      audience: 'All',
      message: 'hello',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: null,
      isActive: false
    })
  })

  it('propagates gateway errors', async () => {
    const gw = gateway({ create: vi.fn().mockRejectedValue(new Error('boom')) })
    const create = createCreateAnnouncementUseCase(gw)
    await expect(create({
      severity: 'Info',
      audience: 'Schools',
      message: 'x',
      startsAt: '2026-05-13T10:00:00Z',
      endsAt: null,
      isActive: true
    })).rejects.toThrow('boom')
  })
})
