namespace Soma.Modules.Identity.Entities;

public class PlatformRole
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }

    // Seeded built-in roles (super_admin, support_agent, billing_manager,
    // technical_admin, content_manager) have IsSystem=true. They cannot be
    // renamed or deleted via the UI — only their permissions are editable.
    // Operator-created roles default to false.
    public bool IsSystem { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
