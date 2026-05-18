import { describe, expect, it, vi } from 'vitest'
import type { PlatformUsersGateway } from '../ports'
import { createDeactivatePlatformUserUseCase } from '../deactivatePlatformUserUseCase'

describe('deactivatePlatformUserUseCase', () => {
  it('calls the gateway with the id', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn(),
      create: vi.fn(),
      deactivate: vi.fn().mockResolvedValue(undefined)
    }
    const deactivate = createDeactivatePlatformUserUseCase(gateway)
    await deactivate('pu_42')
    expect(gateway.deactivate).toHaveBeenCalledWith('pu_42')
  })

  it('propagates gateway errors (self-deactivate, last super_admin, etc.)', async () => {
    const gateway: PlatformUsersGateway = {
      list: vi.fn(),
      create: vi.fn(),
      deactivate: vi.fn().mockRejectedValue(new Error('conflict'))
    }
    const deactivate = createDeactivatePlatformUserUseCase(gateway)
    await expect(deactivate('pu_42')).rejects.toThrow('conflict')
  })
})
