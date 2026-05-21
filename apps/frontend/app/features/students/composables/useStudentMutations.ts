import { createHttpStudentsGateway } from '~/features/students/infrastructure/httpStudentsGateway'
import { createCreateStudentUseCase } from '~/features/students/application/createStudentUseCase'
import { createUpdateStudentUseCase } from '~/features/students/application/updateStudentUseCase'
import { createTransferStudentUseCase } from '~/features/students/application/transferStudentUseCase'
import { createChangeStatusUseCase } from '~/features/students/application/changeStatusUseCase'
import { createUploadPhotoUseCase } from '~/features/students/application/uploadPhotoUseCase'
import type {
  CreateStudentInput,
  Student,
  StudentStatus,
  TransferStudentInput,
  UpdateStudentInput
} from '~/features/students/domain/types'

// Composition root for the Students write-path. Exposes plain async actions;
// callers (the new/edit pages, the detail-page action modals) own their own
// submitting/error UI state, mirroring the LoginCard pattern rather than
// wrapping these in useAsyncData (mutations shouldn't re-run on watch).
export function useStudentMutations() {
  const gateway = createHttpStudentsGateway(useApi())
  const createStudent = createCreateStudentUseCase(gateway)
  const updateStudent = createUpdateStudentUseCase(gateway)
  const transferStudent = createTransferStudentUseCase(gateway)
  const changeStatus = createChangeStatusUseCase(gateway)
  const uploadPhoto = createUploadPhotoUseCase(gateway)

  return {
    create: (input: CreateStudentInput) => createStudent(input),
    update: (id: string, input: UpdateStudentInput) => updateStudent(id, input),
    transfer: (id: string, input: TransferStudentInput) => transferStudent(id, input),
    changeStatus: (student: Student, status: StudentStatus) => changeStatus(student, status),
    uploadPhoto: (id: string, file: File) => uploadPhoto(id, file),
    removePhoto: (id: string) => gateway.removePhoto(id)
  }
}
