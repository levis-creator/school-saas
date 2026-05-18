import { describe, expect, it, vi } from 'vitest'
import type { PlatformStats } from '~/features/platform-stats/domain/types'
import type { StatsGateway } from '../ports'
import { createGetStatsUseCase } from '../getStatsUseCase'

const sample: PlatformStats = {
  totalSchools: 12,
  activeSchools: 10,
  suspendedSchools: 1,
  pendingVerificationSchools: 1,
  totalStudents: 3200,
  totalUsers: 410
}

describe('getStatsUseCase', () => {
  it('returns whatever the gateway returns', async () => {
    const gateway: StatsGateway = { getStats: vi.fn().mockResolvedValue(sample) }
    const getStats = createGetStatsUseCase(gateway)
    expect(await getStats()).toEqual(sample)
    expect(gateway.getStats).toHaveBeenCalledOnce()
  })

  it('propagates gateway errors', async () => {
    const gateway: StatsGateway = { getStats: vi.fn().mockRejectedValue(new Error('502')) }
    const getStats = createGetStatsUseCase(gateway)
    await expect(getStats()).rejects.toThrow('502')
  })
})
