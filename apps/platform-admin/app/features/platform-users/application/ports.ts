import type { Paginated, PlatformOperator, PlatformRoleSlug } from '~/features/platform-users/domain/types'

export interface ListPlatformUsersParams {
  page?: number
  pageSize?: number
  search?: string
}

export interface CreatePlatformUserInput {
  email: string
  firstName: string
  lastName: string
  roleSlug: PlatformRoleSlug
  password: string
}

export interface PlatformUsersGateway {
  list(params: ListPlatformUsersParams): Promise<Paginated<PlatformOperator>>
  create(input: CreatePlatformUserInput): Promise<PlatformOperator>
  deactivate(id: string): Promise<void>
}
