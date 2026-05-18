import { describe, expect, it, vi } from 'vitest'
import { AuditAction, type AuditLogEntry } from '~/features/platform-audit/domain/types'
import type { AuditGateway } from '../ports'
import { createListAuditLogsUseCase } from '../listAuditLogsUseCase'

const sample: AuditLogEntry = {
  id: 'log_1',
  schoolId: 'sch_1',
  schoolSubdomain: 'kilimani',
  userId: 'usr_1',
  userEmail: 'a@b',
  actorRole: 'super_admin',
  action: AuditAction.BusinessEvent,
  entityType: 'School',
  entityId: 'sch_1',
  code: 'school.suspended',
  correlationId: 'corr_abc',
  createdAt: '2026-01-01T00:00:00Z'
}

describe('listAuditLogsUseCase', () => {
  it('forwards filter + pagination params to the gateway', async () => {
    const gateway: AuditGateway = {
      list: vi.fn().mockResolvedValue({ items: [sample], page: 1, pageSize: 25, total: 1 }),
      get: vi.fn()
    }
    const list = createListAuditLogsUseCase(gateway)

    await list({ filter: { action: AuditAction.BusinessEvent }, page: 2, pageSize: 50 })

    expect(gateway.list).toHaveBeenCalledWith({
      filter: { action: AuditAction.BusinessEvent },
      page: 2,
      pageSize: 50
    })
  })

  it('defaults to empty params when none provided', async () => {
    const gateway: AuditGateway = {
      list: vi.fn().mockResolvedValue({ items: [], page: 1, pageSize: 25, total: 0 }),
      get: vi.fn()
    }
    const list = createListAuditLogsUseCase(gateway)
    await list()
    expect(gateway.list).toHaveBeenCalledWith({})
  })
})
