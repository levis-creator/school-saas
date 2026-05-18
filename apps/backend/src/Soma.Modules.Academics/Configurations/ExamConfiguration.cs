using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Academics.Entities;
using Soma.Modules.Students.Entities;

namespace Soma.Modules.Academics.Configurations;

public sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> b)
    {
        b.ToTable("exams");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.ClassId, x.AcademicYear, x.Term });

        b.Property(x => x.Name).HasMaxLength(200).IsRequired();
        b.Property(x => x.AcademicYear).HasMaxLength(20).IsRequired();
        b.Property(x => x.Term).HasMaxLength(50).IsRequired();
        b.Property(x => x.GradingSystem).HasConversion<string>().HasMaxLength(30).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        b.HasOne<Class>()
            .WithMany()
            .HasForeignKey(x => x.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
