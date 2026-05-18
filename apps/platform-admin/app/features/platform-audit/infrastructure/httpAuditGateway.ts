import type { ApiClient } from '~/core/http/types'
import type { AuditGateway, ListAuditLogsParams } from '~/features/platform-audit/application/ports'
import type { AuditLogDetail, AuditLogEntry } from '~/features/platform-audit/domain/types'
import type { Paginated } from '~/features/platform-users/domain/types'

interface BackendListResponse {
  items: AuditLogEntry[]
  page: number
  pageSize: number
  total: number
}

export function createHttpAuditGateway(api: ApiClient): AuditGateway {
  return {
    async list({ filter = {}, page, pageSize }: ListAuditLogsParams) {
      const res = await api<BackendListResponse>('/platform/audit-log', {
        params: {
          page,
          pageSize,
          schoolId: filter.schoolId || undefined,
          userId: filter.userId || undefined,
          action: filter.action,
          entityType: filter.entityType || undefined,
          code: filter.code || undefined,
          from: filter.from || undefined,
          to: filter.to || undefined
        }
      })
      return res as Paginated<AuditLogEntry>
    },
    async get(id: string) {
      try {
        return await api<AuditLogDetail>(`/platform/audit-log/${id}`)
      } catch (err: unknown) {
        const status = (err as { statusCode?: number, response?: { status?: number } })?.statusCode
          ?? (err as { response?: { status?: number } })?.response?.status
        if (status === 404) return null
        throw err
      }
    }
  }
}
