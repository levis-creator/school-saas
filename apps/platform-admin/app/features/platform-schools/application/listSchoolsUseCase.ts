import type { PlatformSchool } from '~/features/platform-schools/domain/types'
import type { ListSchoolsParams, SchoolsGateway } from '~/features/platform-schools/application/ports'

export type ListSchoolsUseCase = (params?: ListSchoolsParams) => Promise<PlatformSchool[]>

export function createListSchoolsUseCase(gateway: SchoolsGateway): ListSchoolsUseCase {
  return (params = {}) => gateway.list(params)
}
