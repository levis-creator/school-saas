using Soma.Common.Abstractions;

namespace Soma.Modules.Fees.Entities;

public class FeeStructureItem : ITenantScoped
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public Guid FeeStructureId { get; set; }
    public string Name { get; set; } = null!;
    public decimal AmountKes { get; set; }
}
