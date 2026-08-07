using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class ArcaAccessConfiguration : IEntityTypeConfiguration<ArcaAccess>
{
    public void Configure(EntityTypeBuilder<ArcaAccess> builder)
    {
        builder.ToTable("arca_accesses");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Description).IsRequired().HasMaxLength(200);
        builder.Property(a => a.Cuit).IsRequired().HasMaxLength(13);
        builder.Property(a => a.PasswordHash).IsRequired();
        builder.Property(a => a.TaxRegistrationType).IsRequired();

        builder.HasOne(a => a.Client)
               .WithMany(c => c.ArcaAccesses)
               .HasForeignKey(a => a.ClientId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
