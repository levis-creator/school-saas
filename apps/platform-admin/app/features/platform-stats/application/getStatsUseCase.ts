import type { PlatformStats } from '~/features/platform-stats/domain/types'
import type { StatsGateway } from '~/features/platform-stats/application/ports'

export type GetStatsUseCase = () => Promise<PlatformStats>

// Thin today (just delegates) — kept as a use case so future cross-cutting
// concerns (caching, retries, derived metrics) have an obvious home that
// doesn't bleed into the gateway or the composable.
export function createGetStatsUseCase(gateway: StatsGateway): GetStatsUseCase {
  return () => gateway.getStats()
}
