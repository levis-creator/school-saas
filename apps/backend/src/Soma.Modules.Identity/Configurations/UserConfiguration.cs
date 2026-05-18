using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Soma.Modules.Identity.Entities;

namespace Soma.Modules.Identity.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);

        b.Property(x => x.Email).HasMaxLength(320).IsRequired();
        b.HasIndex(x => x.Email).IsUnique();

        b.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(20);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();

        b.Property(x => x.EmailVerificationTokenHash).HasMaxLength(200);
        b.HasIndex(x => x.EmailVerificationTokenHash);

        b.Property(x => x.Xmin).IsRowVersion();
    }
}
