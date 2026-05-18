import { describe, expect, it, vi } from 'vitest'
import type { SchoolsGateway } from '../ports'
import { createCheckSubdomainUseCase } from '../checkSubdomainUseCase'
import { SubdomainAvailabilityReason } from '~/features/platform-schools/domain/types'

function gateway(checkSubdomain: SchoolsGateway['checkSubdomain']): SchoolsGateway {
  return {
    list: vi.fn(),
    get: vi.fn(),
    create: vi.fn(),
    checkSubdomain,
    resendInvite: vi.fn(),
    suspend: vi.fn(),
    reactivate: vi.fn()
  }
}

describe('checkSubdomainUseCase', () => {
  it('normalizes and forwards the subdomain', async () => {
    const check = vi.fn().mockResolvedValue({
      subdomain: 'acme',
      available: true,
      reason: SubdomainAvailabilityReason.Available
    })
    const useCase = createCheckSubdomainUseCase(gateway(check))

    await useCase('  ACME  ')

    expect(check).toHaveBeenCalledWith('acme')
  })

  it('propagates gateway errors', async () => {
    const check = vi.fn().mockRejectedValue(new Error('network'))
    const useCase = createCheckSubdomainUseCase(gateway(check))

    await expect(useCase('acme')).rejects.toThrow('network')
  })
})
