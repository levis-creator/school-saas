// Mirrors backend Soma.Modules.Students enums — serialised as integers by
// ASP.NET defaults (no JsonStringEnumConverter is registered). Order matters;
// keep aligned with the C# enums.
export const Gender = {
  Female: 0,
  Male: 1,
  Other: 2
} as const

export type Gender = typeof Gender[keyof typeof Gender]

const GENDER_LABELS: Record<Gender, string> = {
  [Gender.Female]: 'Female',
  [Gender.Male]: 'Male',
  [Gender.Other]: 'Other'
}

export function genderLabel(gender: Gender): string {
  return GENDER_LABELS[gender] ?? 'Unknown'
}

export const StudentStatus = {
  Active: 0,
  Graduated: 1,
  Transferred: 2,
  Suspended: 3,
  Withdrawn: 4
} as const

export type StudentStatus = typeof StudentStatus[keyof typeof StudentStatus]

const STATUS_LABELS: Record<StudentStatus, string> = {
  [StudentStatus.Active]: 'Active',
  [StudentStatus.Graduated]: 'Graduated',
  [StudentStatus.Transferred]: 'Transferred',
  [StudentStatus.Suspended]: 'Suspended',
  [StudentStatus.Withdrawn]: 'Withdrawn'
}

export function studentStatusLabel(status: StudentStatus): string {
  return STATUS_LABELS[status] ?? 'Unknown'
}

// Nuxt UI badge colour per status so the list + detail stay consistent.
type BadgeColor = 'success' | 'neutral' | 'warning' | 'error' | 'info'
const STATUS_COLORS: Record<StudentStatus, BadgeColor> = {
  [StudentStatus.Active]: 'success',
  [StudentStatus.Graduated]: 'info',
  [StudentStatus.Transferred]: 'warning',
  [StudentStatus.Suspended]: 'error',
  [StudentStatus.Withdrawn]: 'neutral'
}

export function studentStatusColor(status: StudentStatus): BadgeColor {
  return STATUS_COLORS[status] ?? 'neutral'
}

// Row shape from GET /students. Mirrors StudentListItemDto.
export interface StudentListItem {
  id: string
  admissionNumber: string
  firstName: string
  lastName: string
  gender: Gender
  status: StudentStatus
  currentClassId: string | null
  currentClassName: string | null
}

// Full student from GET /students/{id}. Mirrors StudentResponseDto.
// dateOfBirth is an ISO date string (DateOnly serialises as "yyyy-MM-dd").
export interface Student {
  id: string
  admissionNumber: string
  firstName: string
  lastName: string
  middleName: string | null
  dateOfBirth: string
  gender: Gender
  status: StudentStatus
  currentClassId: string | null
  photoUrl: string | null
  // Optimistic-concurrency token echoed back on update/transfer; a stale value
  // is rejected by the backend with 409.
  xmin: number
  // Linked user account (the student's own login), or null. Drives the
  // student role's own-record data scope.
  userId: string | null
}

// Payload for POST /students. Mirrors CreateStudentDto. dateOfBirth is a
// "yyyy-MM-dd" string; gender is the integer enum.
export interface CreateStudentInput {
  admissionNumber: string
  firstName: string
  lastName: string
  middleName: string | null
  dateOfBirth: string
  gender: Gender
  currentClassId: string | null
}

// Payload for POST /students/{id}/transfer. Mirrors TransferStudentDto: moves
// the student to a different class. xmin is the token read from the student.
export interface TransferStudentInput {
  targetClassId: string
  xmin: number
}

// Payload for PATCH /students/{id}. Mirrors UpdateStudentDto. Admission number
// and class are not editable here (class moves via the transfer endpoint);
// status is carried through unchanged by the basic-fields edit form. xmin is
// the token read from the student being edited.
export interface UpdateStudentInput {
  firstName: string
  lastName: string
  middleName: string | null
  dateOfBirth: string
  gender: Gender
  status: StudentStatus
  xmin: number
}

// Mirrors ClassListItemDto from GET /students/classes.
export interface ClassListItem {
  id: string
  name: string
  level: string
  academicYear: string
}

// Mirrors Soma.Common.Dtos.PaginatedResponse<T>.
export interface Paginated<T> {
  items: T[]
  page: number
  pageSize: number
  totalItems: number
  totalPages: number
}

// Inputs to the list query. classId/search are optional filters.
export interface ListStudentsParams {
  page: number
  pageSize: number
  search?: string
  classId?: string | null
}

export function fullName(s: { firstName: string, lastName: string, middleName?: string | null }): string {
  return [s.firstName, s.middleName, s.lastName].filter(Boolean).join(' ')
}

// Student photos are served through the authed proxy, not a public URL: the API
// returns photoUrl as a relative path ("students/{id}/photo?v=..") which we
// prefix with the proxy base so an <img>/<UAvatar> can load it (the session
// cookie rides along same-origin and the proxy attaches the bearer). The `v`
// query busts the browser cache when the photo changes.
export function studentPhotoSrc(photoUrl: string | null): string | undefined {
  return photoUrl ? `/api/proxy/${photoUrl}` : undefined
}

// Client-side photo constraints, mirrored on the backend (5 MB; JPEG/PNG/WebP).
export const MAX_PHOTO_BYTES = 5 * 1024 * 1024
export const ALLOWED_PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'] as const
