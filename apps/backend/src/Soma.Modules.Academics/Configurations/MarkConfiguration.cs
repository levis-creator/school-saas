using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Academics.Entities;
using Soma.Modules.Students.Entities;

namespace Soma.Modules.Academics.Configurations;

public sealed class MarkConfiguration : IEntityTypeConfiguration<Mark>
{
    public void Configure(EntityTypeBuilder<Mark> b)
    {
        b.ToTable("marks");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.ExamId, x.StudentId, x.Subject }).IsUnique();

        b.Property(x => x.Subject).HasMaxLength(100).IsRequired();
        b.Property(x => x.Score).HasColumnType("numeric(6,2)").IsRequired();
        b.Property(x => x.MaxScore).HasColumnType("numeric(6,2)").IsRequired();
        b.Property(x => x.Grade).HasMaxLength(5);

        b.HasOne<Exam>()
            .WithMany()
            .HasForeignKey(x => x.ExamId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne<Student>()
            .WithMany()
            .HasForeignKey(x => x.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
