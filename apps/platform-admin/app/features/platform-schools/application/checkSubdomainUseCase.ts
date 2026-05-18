import type { SchoolsGateway } from '~/features/platform-schools/application/ports'
import type { SubdomainAvailability } from '~/features/platform-schools/domain/types'

export type CheckSubdomainUseCase = (subdomain: string) => Promise<SubdomainAvailability>

export function createCheckSubdomainUseCase(gateway: SchoolsGateway): CheckSubdomainUseCase {
  return (subdomain) => gateway.checkSubdomain(subdomain.trim().toLowerCase())
}
