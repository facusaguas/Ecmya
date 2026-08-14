using EMCYA.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EMCYA.Infrastructure.Persistence.Configurations;

public class ReportFileConfiguration : IEntityTypeConfiguration<ReportFile>
{
    public void Configure(EntityTypeBuilder<ReportFile> builder)
    {
        builder.ToTable("report_files");
        builder.HasKey(rf => rf.Id);
        
        builder.Property(rf => rf.Id)
            .HasColumnName("id");
        
        builder.Property(rf => rf.ReportId)
            .HasColumnName("report_id")
            .IsRequired();
        
        builder.Property(rf => rf.FileName)
            .HasColumnName("file_name")
            .IsRequired()
            .HasMaxLength(255);
        
        builder.Property(rf => rf.Extension)
            .HasColumnName("extension")
            .IsRequired()
            .HasMaxLength(50);
        
        builder.Property(rf => rf.FilePath)
            .HasColumnName("file_path")
            .IsRequired()
            .HasMaxLength(500);
        
        builder.Property(rf => rf.UploadedAt)
            .HasColumnName("uploaded_at")
            .IsRequired();
        
        builder.HasOne(rf => rf.Report)
            .WithMany(r => r.Files)
            .HasForeignKey(rf => rf.ReportId)
            .OnDelete(DeleteBehavior.Cascade);
        
        // Indexes
        builder.HasIndex(rf => rf.ReportId)
            .HasDatabaseName("ix_report_files_report_id");
        builder.HasIndex(rf => rf.UploadedAt)
            .HasDatabaseName("ix_report_files_uploaded_at");
    }
}
