using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class ClientEmailConfiguration : IEntityTypeConfiguration<ClientEmail>
{
    public void Configure(EntityTypeBuilder<ClientEmail> builder)
    {
        builder.ToTable("client_emails");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(200);

        builder.HasOne(e => e.Client)
               .WithMany(c => c.ClientEmails)
               .HasForeignKey(e => e.ClientId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ClientId, e.Email }).IsUnique();
    }
}
