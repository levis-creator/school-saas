import { describe, expect, it, vi } from 'vitest'
import { AuditAction, type AuditLogDetail } from '~/features/platform-audit/domain/types'
import type { AuditGateway } from '../ports'
import { createGetAuditLogUseCase } from '../getAuditLogUseCase'

const sample: AuditLogDetail = {
  id: 'log_1',
  schoolId: 'sch_1',
  schoolSubdomain: 'kilimani',
  userId: null,
  userEmail: null,
  actorRole: null,
  action: AuditAction.Updated,
  entityType: 'School',
  entityId: 'sch_1',
  code: null,
  correlationId: null,
  beforeJson: '{"name":"old"}',
  afterJson: '{"name":"new"}',
  createdAt: '2026-01-01T00:00:00Z'
}

describe('getAuditLogUseCase', () => {
  it('returns whatever the gateway returns', async () => {
    const gateway: AuditGateway = { list: vi.fn(), get: vi.fn().mockResolvedValue(sample) }
    const get = createGetAuditLogUseCase(gateway)
    expect(await get('log_1')).toEqual(sample)
    expect(gateway.get).toHaveBeenCalledWith('log_1')
  })

  it('returns null when not found', async () => {
    const gateway: AuditGateway = { list: vi.fn(), get: vi.fn().mockResolvedValue(null) }
    const get = createGetAuditLogUseCase(gateway)
    expect(await get('missing')).toBeNull()
  })
})
