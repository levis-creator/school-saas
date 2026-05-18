import type {
  ImpersonationHandoffResponse,
  ImpersonationTokenResponse
} from '~/features/platform-impersonation/domain/types'

// Two-stage gateway: backend issues the school JWT (`start`), then the local
// Nuxt server route mints a signed, single-use ticket for the cross-subdomain
// handoff (`handoff`). The two are separate because they hit completely
// different endpoints (backend API vs same-origin /api route).
export interface ImpersonationGateway {
  start(input: { schoolId: string, userId: string, reason: string }): Promise<ImpersonationTokenResponse>
  handoff(input: { token: ImpersonationTokenResponse, subdomain: string }): Promise<ImpersonationHandoffResponse>
}
