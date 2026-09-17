using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class VoucherReportConfiguration : IEntityTypeConfiguration<VoucherReport>
{
    public void Configure(EntityTypeBuilder<VoucherReport> builder)
    {
        builder.ToTable("voucher_reports");
        builder.HasKey(vr => vr.Id);
        
        builder.Property(vr => vr.Id)
            .HasColumnName("id");
        
        builder.Property(vr => vr.ClientId)
            .HasColumnName("client_id")
            .IsRequired();
        
        builder.Property(vr => vr.Month)
            .HasColumnName("month")
            .IsRequired();
        
        builder.Property(vr => vr.Year)
            .HasColumnName("year")
            .IsRequired();
        
        builder.Property(vr => vr.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        
        builder.Property(vr => vr.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone");
        
        builder.Property(vr => vr.Status)
            .HasColumnName("status")
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("Nuevo");
        
        builder.Property(vr => vr.CreatedBy)
            .HasColumnName("created_by")
            .HasMaxLength(100);
        
        // Información del procesamiento
        builder.Property(vr => vr.TotalImagesUploaded)
            .HasColumnName("total_images_uploaded")
            .HasDefaultValue(0);
        
        builder.Property(vr => vr.TotalImagesProcessed)
            .HasColumnName("total_images_processed")
            .HasDefaultValue(0);
        
        builder.Property(vr => vr.ProcessingStartedAt)
            .HasColumnName("processing_started_at")
            .HasColumnType("timestamp with time zone");
        
        builder.Property(vr => vr.ProcessingCompletedAt)
            .HasColumnName("processing_completed_at")
            .HasColumnType("timestamp with time zone");
        
        // Resultado del procesamiento
        builder.Property(vr => vr.ExcelFilePath)
            .HasColumnName("excel_file_path")
            .HasMaxLength(500);
        
        builder.Property(vr => vr.TotalAmount)
            .HasColumnName("total_amount")
            .HasColumnType("numeric(15,2)");
        
        // Webhook n8n
        builder.Property(vr => vr.N8nWebhookTriggered)
            .HasColumnName("n8n_webhook_triggered")
            .HasDefaultValue(false);
        
        builder.Property(vr => vr.N8nResponseData)
            .HasColumnName("n8n_response_data")
            .HasColumnType("jsonb");
        
        // Relaciones
        builder.HasOne(vr => vr.Client)
            .WithMany()
            .HasForeignKey(vr => vr.ClientId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Índices
        builder.HasIndex(vr => new { vr.ClientId, vr.Year, vr.Month })
            .HasDatabaseName("ix_voucher_reports_client_id_year_month");
        
        builder.HasIndex(vr => vr.Status)
            .HasDatabaseName("ix_voucher_reports_status");
    }
}
