import type { SchoolsGateway } from '~/features/platform-schools/application/ports'

export type ReactivateSchoolUseCase = (id: string) => Promise<void>

export function createReactivateSchoolUseCase(gateway: SchoolsGateway): ReactivateSchoolUseCase {
  return (id: string) => gateway.reactivate(id)
}
