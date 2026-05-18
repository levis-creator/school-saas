import type { PlatformUsersGateway } from '~/features/platform-users/application/ports'

export type DeactivatePlatformUserUseCase = (id: string) => Promise<void>

export function createDeactivatePlatformUserUseCase(gateway: PlatformUsersGateway): DeactivatePlatformUserUseCase {
  return id => gateway.deactivate(id)
}
