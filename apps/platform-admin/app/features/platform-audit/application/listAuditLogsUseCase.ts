import type { AuditLogEntry } from '~/features/platform-audit/domain/types'
import type { AuditGateway, ListAuditLogsParams } from '~/features/platform-audit/application/ports'
import type { Paginated } from '~/features/platform-users/domain/types'

export type ListAuditLogsUseCase = (params?: ListAuditLogsParams) => Promise<Paginated<AuditLogEntry>>

export function createListAuditLogsUseCase(gateway: AuditGateway): ListAuditLogsUseCase {
  return (params = {}) => gateway.list(params)
}
