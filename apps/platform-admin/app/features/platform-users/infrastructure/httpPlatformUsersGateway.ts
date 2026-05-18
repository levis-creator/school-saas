import type { ApiClient } from '~/core/http/types'
import type {
  CreatePlatformUserInput,
  ListPlatformUsersParams,
  PlatformUsersGateway
} from '~/features/platform-users/application/ports'
import type { Paginated, PlatformOperator } from '~/features/platform-users/domain/types'

// Backend wire format matches PaginatedResponse<PlatformUserListItemDto>.
// Kept local to the infrastructure layer — domain types stay transport-agnostic.
interface BackendListResponse {
  items: PlatformOperator[]
  page: number
  pageSize: number
  total: number
}

export function createHttpPlatformUsersGateway(api: ApiClient): PlatformUsersGateway {
  return {
    async list({ page, pageSize, search }: ListPlatformUsersParams) {
      const res = await api<BackendListResponse>('/platform/users', {
        params: { page, pageSize, search }
      })
      return res as Paginated<PlatformOperator>
    },
    async create(input: CreatePlatformUserInput) {
      return await api<PlatformOperator>('/platform/users', {
        method: 'POST',
        body: input
      })
    },
    async deactivate(id: string) {
      await api(`/platform/users/${id}`, { method: 'DELETE' })
    }
  }
}
