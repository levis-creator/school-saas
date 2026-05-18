import type { SchoolsGateway } from '~/features/platform-schools/application/ports'
import { CreateSchoolValidationError } from '~/features/platform-schools/domain/errors'
import type { CreateSchoolInput, CreateSchoolResponse } from '~/features/platform-schools/domain/types'

export type CreateSchoolUseCase = (input: CreateSchoolInput) => Promise<CreateSchoolResponse>

const SUBDOMAIN_REGEX = /^[a-z0-9-]+$/
const HEX_COLOR_REGEX = /^#[0-9a-fA-F]{6}$/
const EMAIL_REGEX = /^[^@\s]+@[^@\s]+\.[^@\s]+$/
const NOTES_MAX_BYTES = 2048

// Client-side guard mirroring CreatePlatformSchoolDtoValidator. The backend
// is the source of truth, but failing fast here makes the wizard responsive
// and surfaces the offending field without a round trip.
export function createCreateSchoolUseCase(gateway: SchoolsGateway): CreateSchoolUseCase {
  return async (input: CreateSchoolInput) => {
    // Normalize first; validate on the normalized values so leading/trailing
    // whitespace doesn't trip otherwise-valid inputs.
    const normalized = {
      ...input,
      subdomain: input.subdomain.trim().toLowerCase(),
      schoolName: input.schoolName.trim(),
      tierSlug: input.tierSlug.trim(),
      ownerEmail: input.ownerEmail.trim().toLowerCase(),
      ownerFirstName: input.ownerFirstName.trim(),
      ownerLastName: input.ownerLastName.trim(),
      brandPrimaryColor: input.brandPrimaryColor?.trim() || null,
      notes: input.notes?.trim() || null
    }

    if (!normalized.subdomain || !SUBDOMAIN_REGEX.test(normalized.subdomain)) {
      throw new CreateSchoolValidationError('subdomain',
        'Subdomain may only contain lowercase letters, digits, and hyphens.')
    }
    if (!normalized.schoolName) {
      throw new CreateSchoolValidationError('schoolName', 'School name is required.')
    }
    if (!normalized.tierSlug) {
      throw new CreateSchoolValidationError('tierSlug', 'Pick a tier before continuing.')
    }
    if (!EMAIL_REGEX.test(normalized.ownerEmail)) {
      throw new CreateSchoolValidationError('ownerEmail', 'Owner email is invalid.')
    }
    if (!normalized.ownerFirstName || !normalized.ownerLastName) {
      throw new CreateSchoolValidationError('ownerName', 'Owner first and last name are required.')
    }
    if (normalized.brandPrimaryColor && !HEX_COLOR_REGEX.test(normalized.brandPrimaryColor)) {
      throw new CreateSchoolValidationError('brandPrimaryColor',
        'Brand color must be a hex value like #1e40af.')
    }
    if (normalized.notes && new TextEncoder().encode(normalized.notes).byteLength > NOTES_MAX_BYTES) {
      throw new CreateSchoolValidationError('notes',
        `Notes must be ${NOTES_MAX_BYTES} bytes or fewer.`)
    }

    return await gateway.create(normalized)
  }
}
