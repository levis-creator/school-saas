import type { ApiClient } from '~/core/http/types'
import type {
  ChangeTierInput,
  CreateSubscriptionInput,
  ListSubscriptionsParams,
  ReasonInput,
  SubscriptionsGateway
} from '~/features/platform-subscriptions/application/ports'
import type {
  PlatformSubscription,
  SchoolSubscriptionBundle,
  SubscriptionTier
} from '~/features/platform-subscriptions/domain/types'

export function createHttpSubscriptionsGateway(api: ApiClient): SubscriptionsGateway {
  return {
    async list({ page, pageSize, schoolId, status }: ListSubscriptionsParams) {
      return await api<PlatformSubscription[]>('/platform/subscriptions', {
        params: { page, pageSize, schoolId, status }
      })
    },
    async get(id: string) {
      return await api<PlatformSubscription>(`/platform/subscriptions/${id}`)
    },
    async getForSchool(schoolId: string) {
      return await api<SchoolSubscriptionBundle>(`/platform/schools/${schoolId}/subscription`)
    },
    async listTiers() {
      return await api<SubscriptionTier[]>('/platform/subscription-tiers')
    },
    async create(input: CreateSubscriptionInput) {
      return await api<PlatformSubscription>('/platform/subscriptions', {
        method: 'POST',
        body: input
      })
    },
    async changeTier(id: string, input: ChangeTierInput) {
      return await api<PlatformSubscription>(`/platform/subscriptions/${id}/change-tier`, {
        method: 'POST',
        body: input
      })
    },
    async suspend(id: string, input: ReasonInput) {
      await api(`/platform/subscriptions/${id}/suspend`, {
        method: 'POST',
        body: input
      })
    },
    async reactivate(id: string) {
      await api(`/platform/subscriptions/${id}/reactivate`, {
        method: 'POST'
      })
    },
    async cancel(id: string, input: ReasonInput) {
      await api(`/platform/subscriptions/${id}/cancel`, {
        method: 'POST',
        body: input
      })
    }
  }
}
