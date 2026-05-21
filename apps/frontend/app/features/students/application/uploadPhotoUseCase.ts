import type { StudentsGateway } from '~/features/students/application/ports'
import {
  ALLOWED_PHOTO_TYPES,
  MAX_PHOTO_BYTES,
  type Student
} from '~/features/students/domain/types'

export type UploadPhotoUseCase = (id: string, file: File) => Promise<Student>

// Validates the file client-side (same rules as the backend) before uploading,
// so the user gets an instant, specific message instead of a round-trip 400.
export function createUploadPhotoUseCase(gateway: StudentsGateway): UploadPhotoUseCase {
  return async (id, file) => {
    if (!(ALLOWED_PHOTO_TYPES as readonly string[]).includes(file.type)) {
      throw new Error('Photo must be a JPEG, PNG, or WebP image.')
    }
    if (file.size > MAX_PHOTO_BYTES) {
      throw new Error('Photo must be 5 MB or smaller.')
    }
    return await gateway.uploadPhoto(id, file)
  }
}
