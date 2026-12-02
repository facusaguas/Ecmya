using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class VoucherImageConfiguration : IEntityTypeConfiguration<VoucherImage>
{
    public void Configure(EntityTypeBuilder<VoucherImage> builder)
    {
        builder.ToTable("voucher_images");
        builder.HasKey(vi => vi.Id);
        
        builder.Property(vi => vi.Id)
            .HasColumnName("id");
        
        builder.Property(vi => vi.VoucherReportId)
            .HasColumnName("voucher_report_id")
            .IsRequired();
        
        builder.Property(vi => vi.FileName)
            .HasColumnName("file_name")
            .IsRequired()
            .HasMaxLength(255);
        
        builder.Property(vi => vi.Extension)
            .HasColumnName("extension")
            .IsRequired()
            .HasMaxLength(50);
        
        builder.Property(vi => vi.FilePath)
            .HasColumnName("file_path")
            .IsRequired()
            .HasMaxLength(500);
        
        builder.Property(vi => vi.UploadedAt)
            .HasColumnName("uploaded_at")
            .HasColumnType("timestamp with time zone")
            .IsRequired();
        
        // Datos extraídos por IA
        builder.Property(vi => vi.AiExtractedTotal)
            .HasColumnName("ai_extracted_total")
            .HasColumnType("numeric(15,2)");
        
        builder.Property(vi => vi.AiConfidence)
            .HasColumnName("ai_confidence")
            .HasColumnType("numeric(5,2)");
        
        builder.Property(vi => vi.AiExtractedDate)
            .HasColumnName("ai_extracted_date")
            .HasColumnType("timestamp with time zone");
        
        builder.Property(vi => vi.AiExtractedVendor)
            .HasColumnName("ai_extracted_vendor")
            .HasMaxLength(255);
        
        builder.Property(vi => vi.AiProcessingError)
            .HasColumnName("ai_processing_error")
            .HasColumnType("text");
        
        // JSON completo de la respuesta de Gemini
        builder.Property(vi => vi.ProcessData)
            .HasColumnName("process_data")
            .HasColumnType("jsonb");
        
        // Relaciones
        builder.HasOne(vi => vi.VoucherReport)
            .WithMany(vr => vr.Images)
            .HasForeignKey(vi => vi.VoucherReportId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Índices
        builder.HasIndex(vi => vi.VoucherReportId)
            .HasDatabaseName("ix_voucher_images_report_id");
    }
}
