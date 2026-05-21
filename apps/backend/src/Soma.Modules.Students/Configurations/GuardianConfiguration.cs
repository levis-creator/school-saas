using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Configurations;

public sealed class GuardianConfiguration : IEntityTypeConfiguration<Guardian>
{
    public void Configure(EntityTypeBuilder<Guardian> b)
    {
        b.ToTable("guardians");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.Phone });

        b.Property(x => x.Email).HasMaxLength(320);
        b.Property(x => x.Relationship).HasMaxLength(50);

        // Logical link to the guardian's User account (no DB FK — User lives in
        // the Identity module). Indexed for the children scope filter.
        b.HasIndex(x => x.UserId);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
