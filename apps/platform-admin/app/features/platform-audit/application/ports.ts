import type { AuditLogDetail, AuditLogEntry, AuditLogFilter } from '~/features/platform-audit/domain/types'
import type { Paginated } from '~/features/platform-users/domain/types'

export interface ListAuditLogsParams {
  filter?: AuditLogFilter
  page?: number
  pageSize?: number
}

export interface AuditGateway {
  list(params: ListAuditLogsParams): Promise<Paginated<AuditLogEntry>>
  get(id: string): Promise<AuditLogDetail | null>
}
