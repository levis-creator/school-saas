import type { AuditLogDetail } from '~/features/platform-audit/domain/types'
import type { AuditGateway } from '~/features/platform-audit/application/ports'

export type GetAuditLogUseCase = (id: string) => Promise<AuditLogDetail | null>

export function createGetAuditLogUseCase(gateway: AuditGateway): GetAuditLogUseCase {
  return id => gateway.get(id)
}
