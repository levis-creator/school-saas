namespace Soma.Modules.Identity.Services;

// Enforces hard caps from the school's active SubscriptionTier. Both methods
// throw TierCapacityExceededException (mapped to 409) when adding one more of
// the named resource would exceed the cap.
//
// Unlimited tiers (Max*=null on the tier row) short-circuit without counting.
// Schools with no active subscription default to "starter"-style behaviour
// upstream — TierCapacityService treats a missing subscription as "no caps".
public interface ITierCapacityService
{
    // Throws TierCapacityExceededException if the school is at or above
    // MaxStudents. Call BEFORE adding the student or flipping a student from
    // a non-Active status back to Active.
    Task EnsureCanAddStudentAsync(Guid schoolId, CancellationToken ct = default);

    // Same contract as students, but for SchoolMembership rows whose role isn't
    // 'parent' / 'student' (i.e. paying-seat roles).
    Task EnsureCanAddStaffAsync(Guid schoolId, CancellationToken ct = default);

    // No-ops when `roleSlug` is a non-staff role (parent/student). Used at
    // invite time so a parent invitation isn't rejected because the staff
    // seat cap is full.
    Task EnsureCanAddStaffForRoleAsync(Guid schoolId, string roleSlug, CancellationToken ct = default);
}
