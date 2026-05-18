import type { PlatformOperator } from '~/features/platform-users/domain/types'
import type { CreatePlatformUserInput, PlatformUsersGateway } from '~/features/platform-users/application/ports'

export type CreatePlatformUserUseCase = (input: CreatePlatformUserInput) => Promise<PlatformOperator>

export function createCreatePlatformUserUseCase(gateway: PlatformUsersGateway): CreatePlatformUserUseCase {
  return input => gateway.create(input)
}
