import type {
  CreateSchoolInput,
  CreateSchoolResponse,
  PlatformSchool,
  ResendInviteResponse,
  SubdomainAvailability
} from '~/features/platform-schools/domain/types'

export interface ListSchoolsParams {
  page?: number
  pageSize?: number
  search?: string
}

export interface SuspendSchoolInput {
  reason: string
}

export interface SchoolsGateway {
  list(params: ListSchoolsParams): Promise<PlatformSchool[]>
  get(id: string): Promise<PlatformSchool>
  create(input: CreateSchoolInput): Promise<CreateSchoolResponse>
  checkSubdomain(subdomain: string): Promise<SubdomainAvailability>
  resendInvite(id: string): Promise<ResendInviteResponse>
  suspend(id: string, input: SuspendSchoolInput): Promise<void>
  reactivate(id: string): Promise<void>
}
