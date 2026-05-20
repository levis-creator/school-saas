import type { ApiClient } from '~/core/http/types'
import type {
  ListSchoolsParams,
  SchoolsGateway,
  SuspendSchoolInput
} from '~/features/platform-schools/application/ports'
import { CreateSchoolConflictError } from '~/features/platform-schools/domain/errors'
import type {
  CreateSchoolInput,
  CreateSchoolResponse,
  PlatformSchool,
  ResendInviteResponse,
  SubdomainAvailability
} from '~/features/platform-schools/domain/types'

export function createHttpSchoolsGateway(api: ApiClient): SchoolsGateway {
  return {
    async list({ page, pageSize, search }: ListSchoolsParams) {
      return await api<PlatformSchool[]>('/platform/schools', {
        params: { page, pageSize, search }
      })
    },
    async get(id: string) {
      return await api<PlatformSchool>(`/platform/schools/${id}`)
    },
    async create(input: CreateSchoolInput) {
      try {
        return await api<CreateSchoolResponse>('/platform/schools', {
          method: 'POST',
          body: input
        })
      } catch (err: unknown) {
        // Backend uses a single ConflictException for subdomain-taken and
        // email-taken — disambiguate from the message so the wizard can route
        // the error back to the offending step.
        const status = (err as { status?: number, statusCode?: number }).status
          ?? (err as { statusCode?: number }).statusCode
        if (status === 409) {
          const data = (err as { data?: { detail?: string } }).data
          const detail = data?.detail ?? ''
          if (detail.toLowerCase().includes('email')) {
            throw new CreateSchoolConflictError('ownerEmail', detail)
          }
          throw new CreateSchoolConflictError('subdomain', detail || 'Subdomain is already taken.')
        }
        throw err
      }
    },
    async checkSubdomain(subdomain: string) {
      return await api<SubdomainAvailability>('/platform/schools/check-subdomain', {
        method: 'POST',
        body: { subdomain }
      })
    },
    async resendInvite(id: string) {
      return await api<ResendInviteResponse>(`/platform/schools/${id}/resend-invite`, {
        method: 'POST'
      })
    },
    async suspend(id: string, input: SuspendSchoolInput) {
      await api(`/platform/schools/${id}/suspend`, {
        method: 'POST',
        body: input
      })
    },
    async reactivate(id: string) {
      await api(`/platform/schools/${id}/reactivate`, {
        method: 'POST'
      })
    }
  }
}
