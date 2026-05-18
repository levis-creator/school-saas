import type { PlatformStats } from '~/features/platform-stats/domain/types'

export interface StatsGateway {
  getStats(): Promise<PlatformStats>
}
