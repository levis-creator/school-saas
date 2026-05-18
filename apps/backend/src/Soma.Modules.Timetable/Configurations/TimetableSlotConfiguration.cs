using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Students.Entities;
using Soma.Modules.Timetable.Entities;

namespace Soma.Modules.Timetable.Configurations;

public sealed class TimetableSlotConfiguration : IEntityTypeConfiguration<TimetableSlot>
{
    public void Configure(EntityTypeBuilder<TimetableSlot> b)
    {
        b.ToTable("timetable_slots");
        b.HasKey(x => x.Id);

        b.Property(x => x.SchoolId).IsRequired();
        b.HasIndex(x => x.SchoolId);
        b.HasIndex(x => new { x.SchoolId, x.ClassId, x.DayOfWeek, x.StartTime });

        b.Property(x => x.DayOfWeek).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.Property(x => x.Subject).HasMaxLength(100).IsRequired();
        b.Property(x => x.Room).HasMaxLength(50);

        b.HasOne<Class>().WithMany().HasForeignKey(x => x.ClassId).OnDelete(DeleteBehavior.Cascade);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
