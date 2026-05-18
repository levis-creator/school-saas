// Mirrors backend Soma.Modules.Audit.Entities.AuditAction (integer serialized).
export const AuditAction = {
  Created: 0,
  Updated: 1,
  Deleted: 2,
  SoftDeleted: 3,
  BusinessEvent: 4
} as const

export type AuditAction = typeof AuditAction[keyof typeof AuditAction]

const ACTION_LABELS: Record<AuditAction, string> = {
  [AuditAction.Created]: 'Created',
  [AuditAction.Updated]: 'Updated',
  [AuditAction.Deleted]: 'Deleted',
  [AuditAction.SoftDeleted]: 'Soft-deleted',
  [AuditAction.BusinessEvent]: 'Business event'
}

export function auditActionLabel(action: AuditAction): string {
  return ACTION_LABELS[action] ?? 'Unknown'
}

export const AUDIT_ACTIONS: ReadonlyArray<{ value: AuditAction, label: string }>
  = Object.entries(ACTION_LABELS).map(([value, label]) => ({
    value: Number(value) as AuditAction,
    label
  }))

export interface AuditLogEntry {
  id: string
  schoolId: string
  schoolSubdomain: string
  userId: string | null
  // `userEmail` is the resolved actor email — snapshotted at write time when
  // available, otherwise joined live from the users / platform_users tables.
  // For audit rows where the user has been hard-deleted AND no snapshot
  // exists (legacy data), this is null while `userId` is set.
  userEmail: string | null
  actorRole: string | null
  action: AuditAction
  entityType: string
  entityId: string
  code: string | null
  correlationId: string | null
  createdAt: string
}

export interface AuditLogDetail extends AuditLogEntry {
  beforeJson: string | null
  afterJson: string | null
}

export interface AuditLogFilter {
  schoolId?: string
  userId?: string
  action?: AuditAction
  entityType?: string
  code?: string
  from?: string
  to?: string
}
