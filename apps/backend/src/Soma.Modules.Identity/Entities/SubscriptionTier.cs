namespace Soma.Modules.Identity.Entities;

public class SubscriptionTier
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = null!;
    public string Name { get; set; } = null!;
    public decimal MonthlyPriceKes { get; set; }
    public IReadOnlyList<string> Features { get; set; } = Array.Empty<string>();
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }

    // Hard caps enforced at student/staff creation + reactivation. null = no
    // ceiling on that dimension (e.g. an Enterprise plan with unlimited students).
    // Zero is rejected by the validator — a tier that allows zero of something
    // is functionally inactive.
    public int? MaxStudents { get; set; }
    public int? MaxStaff { get; set; }
}
