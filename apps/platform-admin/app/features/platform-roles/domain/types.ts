// Mirrors Soma.Common.Permissions.PlatformPermissions on the backend. Hard-
// coded here for label/grouping presentation only — the backend always
// returns the authoritative list in `PlatformRolesListResponse.allPermissions`
// and we reconcile against that.

export interface PermissionGroup {
  label: string
  codes: readonly string[]
}

export const PLATFORM_PERMISSION_GROUPS: readonly PermissionGroup[] = [
  { label: 'Schools', codes: ['platform.schools.read', 'platform.schools.write'] },
  { label: 'Operators', codes: ['platform.users.read', 'platform.users.write'] },
  { label: 'Audit log', codes: ['platform.audit.read', 'platform.audit.export'] },
  {
    label: 'Roles & permissions',
    codes: ['platform.roles.read', 'platform.roles.write', 'platform.permissions.assign']
  },
  { label: 'Other', codes: ['platform.stats.read', 'platform.impersonate'] }
]

const PERMISSION_LABELS: Record<string, string> = {
  'platform.schools.read': 'View schools',
  'platform.schools.write': 'Suspend/reactivate schools',
  'platform.users.read': 'View operators',
  'platform.users.write': 'Create/deactivate operators',
  'platform.audit.read': 'View audit log',
  'platform.audit.export': 'Export audit log (CSV)',
  'platform.roles.read': 'View roles',
  'platform.roles.write': 'Edit role permissions',
  'platform.permissions.assign': 'Assign per-user overrides',
  'platform.stats.read': 'View platform stats',
  'platform.impersonate': 'Impersonate school users'
}

export function permissionLabel(code: string): string {
  return PERMISSION_LABELS[code] ?? code
}

export interface PlatformRole {
  id: string
  slug: string
  name: string
  description: string | null
  // System roles (seeded by the backend) cannot be renamed or deleted from
  // the UI — only their permissions remain editable. Custom roles created
  // via the operator UI are isSystem=false and fully mutable.
  isSystem: boolean
  permissions: string[]
}

export interface CreatePlatformRoleInput {
  name: string
  description: string | null
  permissions: string[]
}

export interface UpdatePlatformRoleInput {
  name: string
  description: string | null
}

export interface RolesListResponse {
  roles: PlatformRole[]
  allPermissions: string[]
}

export interface PlatformUserOverride {
  permissionCode: string
  isGrant: boolean
}

export interface PlatformUserPermissions {
  userId: string
  roleSlug: string
  rolePermissions: string[]
  overrides: PlatformUserOverride[]
  effectivePermissions: string[]
}
