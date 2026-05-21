import type {
  CreateGuardianInput,
  Guardian,
  GuardianSearchItem,
  LinkGuardianInput,
  UpdateGuardianInput
} from '~/features/students/domain/guardian'

export interface GuardiansGateway {
  // GET /students/{studentId}/guardians
  listForStudent(studentId: string): Promise<Guardian[]>
  // POST /students/{studentId}/guardians — create new + link.
  create(studentId: string, input: CreateGuardianInput): Promise<Guardian>
  // PATCH /students/{studentId}/guardians/{guardianId}
  update(studentId: string, guardianId: string, input: UpdateGuardianInput): Promise<Guardian>
  // POST /students/{studentId}/guardians/link — link an existing guardian.
  linkExisting(studentId: string, input: LinkGuardianInput): Promise<Guardian>
  // DELETE /students/{studentId}/guardians/{guardianId}
  unlink(studentId: string, guardianId: string): Promise<void>
  // GET /guardians?search= — tenant-wide picker for linking.
  search(query: string): Promise<GuardianSearchItem[]>
}
