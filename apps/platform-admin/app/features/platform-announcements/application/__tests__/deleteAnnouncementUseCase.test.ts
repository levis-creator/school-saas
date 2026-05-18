import { describe, expect, it, vi } from 'vitest'
import type { AnnouncementsGateway } from '../ports'
import { createDeleteAnnouncementUseCase } from '../deleteAnnouncementUseCase'

function gateway(overrides: Partial<AnnouncementsGateway> = {}): AnnouncementsGateway {
  return {
    list: vi.fn(),
    create: vi.fn(),
    update: vi.fn(),
    delete: vi.fn().mockResolvedValue(undefined),
    ...overrides
  }
}

describe('deleteAnnouncementUseCase', () => {
  it('forwards the id to the gateway', async () => {
    const gw = gateway()
    const del = createDeleteAnnouncementUseCase(gw)
    await del('ann_42')
    expect(gw.delete).toHaveBeenCalledWith('ann_42')
  })

  it('propagates gateway errors', async () => {
    const gw = gateway({ delete: vi.fn().mockRejectedValue(new Error('not found')) })
    const del = createDeleteAnnouncementUseCase(gw)
    await expect(del('ann_x')).rejects.toThrow('not found')
  })
})
