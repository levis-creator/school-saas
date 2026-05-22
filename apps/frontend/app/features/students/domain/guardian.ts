// Guardian domain types. Mirrors the backend Soma.Modules.Students guardian
// DTOs. Guardians are managed in the context of a student; isPrimaryContact is
// the per-student link flag, xmin the guardian's concurrency token.

export interface Guardian {
  id: string
  firstName: string
  lastName: string
  phone: string
  email: string | null
  relationship: string | null
  isPrimaryContact: boolean
  xmin: number
  // Linked user account (the guardian's login), or null. Drives the parent
  // role's children data scope.
  userId: string | null
}

// Lightweight row for the "link an existing guardian" picker (GET /guardians).
export interface GuardianSearchItem {
  id: string
  firstName: string
  lastName: string
  phone: string
  relationship: string | null
}

// Payload for POST /students/{id}/guardians — create new + link.
export interface CreateGuardianInput {
  firstName: string
  lastName: string
  phone: string
  email: string | null
  relationship: string | null
  isPrimaryContact: boolean
}

// Payload for PATCH /students/{id}/guardians/{gid}.
export interface UpdateGuardianInput {
  firstName: string
  lastName: string
  phone: string
  email: string | null
  relationship: string | null
  isPrimaryContact: boolean
  xmin: number
}

// Payload for POST /students/{id}/guardians/link — link an existing guardian.
export interface LinkGuardianInput {
  guardianId: string
  isPrimaryContact: boolean
}

export function guardianFullName(g: { firstName: string, lastName: string }): string {
  return `${g.firstName} ${g.lastName}`.trim()
}
