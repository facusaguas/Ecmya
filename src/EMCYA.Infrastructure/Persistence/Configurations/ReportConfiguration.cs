using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("reports");
        builder.HasKey(r => r.Id);
        
        builder.Property(r => r.Id)
            .HasColumnName("id");
        
        builder.Property(r => r.ClientId)
            .HasColumnName("client_id")
            .IsRequired();
        
        builder.Property(r => r.ReportType)
            .HasColumnName("report_type")
            .IsRequired()
            .HasMaxLength(50);
        
        builder.Property(r => r.Month)
            .HasColumnName("month")
            .IsRequired();
        
        builder.Property(r => r.Year)
            .HasColumnName("year")
            .IsRequired();
        
        builder.Property(r => r.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();
        
        builder.Property(r => r.UpdatedAt)
            .HasColumnName("updated_at");
        
        builder.Property(r => r.Status)
            .HasColumnName("status")
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("Pending");
        
        builder.Property(r => r.CreatedBy)
            .HasColumnName("created_by")
            .HasMaxLength(100);
        
        // Monthly report Excel extracted values
        builder.Property(r => r.F931Value)
            .HasColumnName("f931_value")
            .HasColumnType("numeric(15,2)");
        
        builder.Property(r => r.SPValue)
            .HasColumnName("sp_value")
            .HasColumnType("numeric(15,2)");
        
        builder.Property(r => r.SOIPAValue)
            .HasColumnName("soipa_value")
            .HasColumnType("numeric(15,2)");
        
        builder.Property(r => r.UTHGRAValue)
            .HasColumnName("uthgra_value")
            .HasColumnType("numeric(15,2)");
        
        builder.Property(r => r.AutonomosValue)
            .HasColumnName("autonomos_value")
            .HasColumnType("numeric(15,2)");
        
        // Tax report Excel extracted values
        builder.Property(r => r.IvaValue)
            .HasColumnName("iva_value")
            .HasColumnType("numeric(18,2)");
        
        builder.Property(r => r.IibbValue)
            .HasColumnName("iibb_value")
            .HasColumnType("numeric(18,2)");
        
        builder.Property(r => r.TemValue)
            .HasColumnName("tem_value")
            .HasColumnType("numeric(18,2)");
        
        builder.HasOne(r => r.Client)
            .WithMany()
            .HasForeignKey(r => r.ClientId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Indexes
        builder.HasIndex(r => new { r.ClientId, r.Year, r.Month })
            .HasDatabaseName("ix_reports_client_id_year_month");
        builder.HasIndex(r => r.ReportType)
            .HasDatabaseName("ix_reports_report_type");
        builder.HasIndex(r => r.Status)
            .HasDatabaseName("ix_reports_status");
    }
}
