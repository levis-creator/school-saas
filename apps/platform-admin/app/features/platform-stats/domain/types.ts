// Mirrors backend Soma.Modules.Platform.Dtos.PlatformStatsDto. Lives in the
// domain layer because it's the platform-stats feature's core concept; the
// shape is dictated by the bounded context, not by the transport.
export interface PlatformStats {
  totalSchools: number
  activeSchools: number
  suspendedSchools: number
  pendingVerificationSchools: number
  totalStudents: number
  totalUsers: number
}
