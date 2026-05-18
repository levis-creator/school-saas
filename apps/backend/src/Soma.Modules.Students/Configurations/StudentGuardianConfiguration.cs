using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Configurations;

public sealed class StudentGuardianConfiguration : IEntityTypeConfiguration<StudentGuardian>
{
    public void Configure(EntityTypeBuilder<StudentGuardian> b)
    {
        b.ToTable("student_guardians");
        b.HasKey(x => new { x.StudentId, x.GuardianId });

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);

        b.HasOne<Student>().WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<Guardian>().WithMany().HasForeignKey(x => x.GuardianId).OnDelete(DeleteBehavior.Cascade);
    }
}
