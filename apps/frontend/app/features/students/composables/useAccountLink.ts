import { createHttpAccountLinkGateway } from '~/features/students/infrastructure/httpAccountLinkGateway'

// Composition root for linking student/guardian records to user accounts and
// for the user picker's search. Thin pass-throughs; callers own UI state.
export function useAccountLink() {
  const gateway = createHttpAccountLinkGateway(useApi())
  return {
    searchUsers: (query: string) => gateway.searchUsers(query),
    setStudentUser: (studentId: string, userId: string | null) => gateway.setStudentUser(studentId, userId),
    setGuardianUser: (studentId: string, guardianId: string, userId: string | null) =>
      gateway.setGuardianUser(studentId, guardianId, userId)
  }
}
