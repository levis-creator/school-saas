import type { SchoolsGateway } from '~/features/platform-schools/application/ports'
import type { ResendInviteResponse } from '~/features/platform-schools/domain/types'

export type ResendInviteUseCase = (id: string) => Promise<ResendInviteResponse>

export function createResendInviteUseCase(gateway: SchoolsGateway): ResendInviteUseCase {
  return (id) => gateway.resendInvite(id)
}
