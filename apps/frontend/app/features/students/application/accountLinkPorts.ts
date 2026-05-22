import type { UserLookupItem } from '~/features/students/domain/accountLink'

// Dedicated gateway for linking student/guardian records to user accounts, kept
// separate from StudentsGateway/GuardiansGateway so those interfaces (and their
// test mocks) stay focused on the core read/write paths.
export interface AccountLinkGateway {
  // GET /users?search= — picker for choosing a user to link.
  searchUsers(query: string): Promise<UserLookupItem[]>
  // PUT /students/{id}/user — set (or clear, with null) the student's account.
  setStudentUser(studentId: string, userId: string | null): Promise<void>
  // PUT /students/{studentId}/guardians/{guardianId}/user
  setGuardianUser(studentId: string, guardianId: string, userId: string | null): Promise<void>
}
