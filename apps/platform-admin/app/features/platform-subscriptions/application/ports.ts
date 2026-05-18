import type {
  PlatformSubscription,
  SchoolSubscriptionBundle,
  SubscriptionStatus,
  SubscriptionTier
} from '~/features/platform-subscriptions/domain/types'

export interface ListSubscriptionsParams {
  page?: number
  pageSize?: number
  schoolId?: string
  status?: SubscriptionStatus
}

export interface CreateSubscriptionInput {
  schoolId: string
  tierSlug: string
  status: SubscriptionStatus
  periodDays?: number | null
}

export interface ChangeTierInput {
  tierSlug: string
}

export interface ReasonInput {
  reason: string
}

export interface SubscriptionsGateway {
  list(params: ListSubscriptionsParams): Promise<PlatformSubscription[]>
  get(id: string): Promise<PlatformSubscription>
  getForSchool(schoolId: string): Promise<SchoolSubscriptionBundle>
  listTiers(): Promise<SubscriptionTier[]>
  create(input: CreateSubscriptionInput): Promise<PlatformSubscription>
  changeTier(id: string, input: ChangeTierInput): Promise<PlatformSubscription>
  suspend(id: string, input: ReasonInput): Promise<void>
  reactivate(id: string): Promise<void>
  cancel(id: string, input: ReasonInput): Promise<void>
}
