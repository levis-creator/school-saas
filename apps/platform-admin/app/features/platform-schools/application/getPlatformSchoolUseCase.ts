import type { PlatformSchool } from '~/features/platform-schools/domain/types'
import type { SchoolsGateway } from '~/features/platform-schools/application/ports'

export type GetPlatformSchoolUseCase = (id: string) => Promise<PlatformSchool>

export function createGetPlatformSchoolUseCase(gateway: SchoolsGateway): GetPlatformSchoolUseCase {
  return (id: string) => gateway.get(id)
}
