using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("clients");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(c => c.LastName).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(200);
        builder.HasIndex(c => c.Email).IsUnique();
        builder.Property(c => c.PasswordHash).IsRequired();
        builder.Property(c => c.Phone).HasMaxLength(30);
        builder.Property(c => c.Company).HasMaxLength(200);
        builder.Property(c => c.Address).HasMaxLength(300);
        builder.Property(c => c.Arca).HasMaxLength(13);
        builder.Property(c => c.IsActive).HasDefaultValue(true);

        builder.HasOne(c => c.Role)
               .WithMany()
               .HasForeignKey(c => c.RoleId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.City)
               .WithMany(ci => ci.Clients)
               .HasForeignKey(c => c.CityId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
