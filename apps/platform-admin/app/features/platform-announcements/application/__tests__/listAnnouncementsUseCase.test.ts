import { describe, expect, it, vi } from 'vitest'
import type { AnnouncementsGateway } from '../ports'
import { createListAnnouncementsUseCase } from '../listAnnouncementsUseCase'

function gateway(overrides: Partial<AnnouncementsGateway> = {}): AnnouncementsGateway {
  return {
    list: vi.fn().mockResolvedValue([]),
    create: vi.fn(),
    update: vi.fn(),
    delete: vi.fn(),
    ...overrides
  }
}

describe('listAnnouncementsUseCase', () => {
  it('forwards filters to the gateway', async () => {
    const gw = gateway()
    const list = createListAnnouncementsUseCase(gw)
    await list({ audience: 'Schools', severity: 'Warning' })
    expect(gw.list).toHaveBeenCalledWith({ audience: 'Schools', severity: 'Warning' })
  })

  it('defaults to no params when none provided', async () => {
    const gw = gateway()
    const list = createListAnnouncementsUseCase(gw)
    await list()
    expect(gw.list).toHaveBeenCalledWith({})
  })
})
