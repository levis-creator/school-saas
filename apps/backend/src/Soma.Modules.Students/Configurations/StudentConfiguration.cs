using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.ToTable("students");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.Property(x => x.AdmissionNumber).HasMaxLength(50).IsRequired();
        b.HasIndex(x => new { x.SchoolId, x.AdmissionNumber }).IsUnique();

        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.MiddleName).HasMaxLength(100);

        b.Property(x => x.Gender).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        b.Property(x => x.PhotoUrl).HasMaxLength(500);

        b.HasIndex(x => x.CurrentClassId);

        // Logical link to the owning User account (no DB FK — User lives in the
        // Identity module). Indexed for the own-record scope filter.
        b.HasIndex(x => x.UserId);

        // Explicit FK with SetNull on class deletion: the student survives,
        // their class assignment clears. Cascade-deleting students because a
        // class was removed would lose history we want to preserve.
        b.HasOne<Class>()
            .WithMany()
            .HasForeignKey(x => x.CurrentClassId)
            .OnDelete(DeleteBehavior.SetNull);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
