import type { Paginated, PlatformOperator } from '~/features/platform-users/domain/types'
import type { ListPlatformUsersParams, PlatformUsersGateway } from '~/features/platform-users/application/ports'

export type ListPlatformUsersUseCase = (params?: ListPlatformUsersParams) => Promise<Paginated<PlatformOperator>>

export function createListPlatformUsersUseCase(gateway: PlatformUsersGateway): ListPlatformUsersUseCase {
  return (params = {}) => gateway.list(params)
}
