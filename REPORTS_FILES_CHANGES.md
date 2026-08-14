# Reports System Modifications - Multiple Files Support

## Date
August 11, 2026

## General Description
The reports system has been modified to support multiple attached files per report, removing obsolete fields `Observaciones`, `ArchivoUrl`, and `MontoTotal`. All entity names, properties, and controllers have been standardized to English.

---

## Changes Made

### 1. Database

#### SQL Scripts Created:
- **`database/modify_reports_table.sql`**: Removes obsolete columns
- **`database/create_report_files_table.sql`**: Creates new files table
- **`database/migration_reports_with_files.sql`**: Consolidated migration script

#### Run the migration:
```bash
psql -U postgres -d emcya_db -f database/migration_reports_with_files.sql
```

#### Changes to `reports` table (NEW TABLE IN ENGLISH):
- ✅ Table name: `reportes` → `reports`
- ✅ Columns in English:
  - `tipo_reporte` → `report_type`
  - `mes` → `month`
  - `anio` → `year`
  - `fecha_creacion` → `created_at`
  - `fecha_actualizacion` → `updated_at`
  - `estado` → `status`
  - `usuario_creador` → `created_by`
- ❌ Removed: `observaciones`, `archivo_url`, `monto_total`
- ✅ Kept: `id`, `client_id`

#### New `report_files` table:
```sql
- id (SERIAL PRIMARY KEY)
- report_id (INT) → FK to reports(id)
- file_name (VARCHAR(255))
- extension (VARCHAR(50))
- file_path (VARCHAR(500))
- uploaded_at (TIMESTAMPTZ)
```

**Complete reports table structure:**
```sql
- id (SERIAL PRIMARY KEY)
- client_id (INT) → FK to clients(id)
- report_type (VARCHAR(50))
- month (INT) CHECK (1-12)
- year (INT) CHECK (2000-2100)
- created_at (TIMESTAMPTZ)
- updated_at (TIMESTAMPTZ)
- status (VARCHAR(20))
- created_by (VARCHAR(100))
```

---

### 2. Domain Entities

#### `src/EMCYA.Domain/Entities/Report.cs` (renamed from Reporte.cs)
**Property name changes:**
- `TipoReporte` → `ReportType`
- `Mes` → `Month`
- `Anio` → `Year`
- `FechaCreacion` → `CreatedAt`
- `FechaActualizacion` → `UpdatedAt`
- `Estado` → `Status`
- `UsuarioCreador` → `CreatedBy`
- `Archivos` → `Files`
- ❌ Removed: `Observaciones`, `ArchivoUrl`, `MontoTotal`

#### `src/EMCYA.Domain/Entities/ReportFile.cs` (renamed from ReporteArchivo.cs)
**Property name changes:**
- `ReporteId` → `ReportId`
- `Reporte` → `Report`
- `Nombre` → `FileName`
- `Extension` → `Extension` (kept)
- `Path` → `FilePath`
- `FechaSubida` → `UploadedAt`

---

### 3. Application DTOs

#### `src/EMCYA.Application/DTOs/ReportDtos.cs` (renamed from ReporteDtos.cs)

**DTO name changes:**
- `ReporteListDto` → `ReportListDto`
- `ReporteDetalleDto` → `ReportDetailDto`
- `ReporteFormDto` → `ReportFormDto`
- `ReporteArchivoDto` → `ReportFileDto`
- `TipoReporteDto` → `ReportTypeDto`

**Property name changes across DTOs:**
- `ClienteId` → `ClientId`
- `ClienteNombre` → `ClientName`
- `TipoReporte` → `ReportType`
- `Mes` → `Month`
- `Anio` → `Year`
- `FechaCreacion` → `CreatedAt`
- `FechaActualizacion` → `UpdatedAt`
- `Estado` → `Status`
- `UsuarioCreador` → `CreatedBy`
- `Archivos` → `Files`
- `ReporteId` → `ReportId`
- `Nombre` → `FileName`
- `Path` → `FilePath`
- `FechaSubida` → `UploadedAt`
- `Codigo` → `Code`
- `Nombre` → `Name`

---

### 4. Application Interfaces

#### `src/EMCYA.Application/Interfaces/IReportService.cs` (renamed from IReporteService.cs)

**Method name changes:**
- `GetReportesByClienteAsync` → `GetReportsByClientAsync`
- `GetReporteByIdAsync` → `GetReportByIdAsync`
- `GetTiposReporteAsync` → `GetReportTypesAsync`

**Parameter name changes:**
- `clienteId` → `clientId`
- `mes` → `month`
- `anio` → `year`
- `tipoReporte` → `reportType`

---

### 5. Web View

#### `src/EMCYA.Web/Views/Salarios/Reportes.cshtml`

**Interface changes:**
- ✅ **Dropzone.js** integration for multiple file upload
- ✅ Visual file list with type-specific icons
- ✅ Delete file buttons before upload
- ✅ Existing files section with download buttons
- ❌ Removed: Total Amount, File URL, and Observations fields

**New table column:**
- Replaced "Monto Total" with "Archivos" showing file count

---

## Controller Implementation (REQUIRED)

You need to update the `SalariesController` (renamed from `SalariosController`) with these methods:

### CreateReport / UpdateReport Method

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> CreateReport(ReportFormDto dto, List<IFormFile> Files)
{
    if (!ModelState.IsValid)
        return BadRequest(ModelState);

    try
    {
        // 1. Create the report
        var report = new Report
        {
            ClientId = dto.ClientId,
            ReportType = dto.ReportType,
            Month = dto.Month,
            Year = dto.Year,
            Status = dto.Status,
            CreatedAt = DateTime.Now,
            CreatedBy = User.Identity?.Name
        };

        await _reportService.CreateAsync(report);

        // 2. Process files if they exist
        if (Files != null && Files.Count > 0)
        {
            // Create folder: wwwroot/uploads/reports/{clientId}-{month}-{year}
            string folderPath = Path.Combine(
                _webHostEnvironment.WebRootPath,
                "uploads",
                "reports",
                $"{dto.ClientId}-{dto.Month}-{dto.Year}"
            );

            // Create directory if it doesn't exist
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Save each file
            foreach (var file in Files)
            {
                if (file.Length > 0)
                {
                    // Generate unique name to avoid overwrites
                    string fileName = Path.GetFileNameWithoutExtension(file.FileName);
                    string extension = Path.GetExtension(file.FileName);
                    string uniqueFileName = $"{fileName}_{Guid.NewGuid()}{extension}";
                    string filePath = Path.Combine(folderPath, uniqueFileName);

                    // Save file physically
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    // Save record in database
                    var reportFile = new ReportFile
                    {
                        ReportId = report.Id,
                        FileName = file.FileName,
                        Extension = extension,
                        FilePath = $"/uploads/reports/{dto.ClientId}-{dto.Month}-{dto.Year}/{uniqueFileName}",
                        UploadedAt = DateTime.Now
                    };

                    await _reportFileService.CreateAsync(reportFile);
                }
            }
        }

        return Ok(new { message = "Report created successfully", id = report.Id });
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error creating report: {ex.Message}");
    }
}
```

### DownloadFile Method

```csharp
[HttpGet]
public async Task<IActionResult> DownloadFile(int id)
{
    try
    {
        var file = await _reportFileService.GetByIdAsync(id);
        
        if (file == null)
            return NotFound("File not found");

        string fullPath = Path.Combine(_webHostEnvironment.WebRootPath, file.FilePath.TrimStart('/'));

        if (!System.IO.File.Exists(fullPath))
            return NotFound("Physical file does not exist");

        var memory = new MemoryStream();
        using (var stream = new FileStream(fullPath, FileMode.Open))
        {
            await stream.CopyToAsync(memory);
        }
        memory.Position = 0;

        var contentType = GetContentType(file.Extension);
        return File(memory, contentType, file.FileName);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error downloading file: {ex.Message}");
    }
}

private string GetContentType(string extension)
{
    return extension.ToLower() switch
    {
        ".pdf" => "application/pdf",
        ".doc" => "application/msword",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".xls" => "application/vnd.ms-excel",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".zip" => "application/zip",
        _ => "application/octet-stream"
    };
}
```

### GetReportsByClient Method (updated)

```csharp
[HttpGet]
public async Task<IActionResult> GetReportsByClient(int clientId, int? month, int? year, string? reportType)
{
    try
    {
        var reports = await _reportService.GetReportsByClientAsync(clientId, month, year, reportType);
        
        var result = reports.Select(r => new ReportListDto
        {
            Id = r.Id,
            ClientId = r.ClientId,
            ReportType = r.ReportType,
            Month = r.Month,
            Year = r.Year,
            CreatedAt = r.CreatedAt,
            Status = r.Status,
            Files = r.Files.Select(f => new ReportFileDto
            {
                Id = f.Id,
                ReportId = f.ReportId,
                FileName = f.FileName,
                Extension = f.Extension,
                FilePath = f.FilePath,
                UploadedAt = f.UploadedAt
            }).ToList()
        });

        return Ok(result);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error retrieving reports: {ex.Message}");
    }
}
```

---

## File Storage Structure

Files will be saved in:
```
wwwroot/
└── uploads/
    └── reports/
        ├── {clientId}-{month}-{year}/
        │   ├── file1_guid.pdf
        │   ├── file2_guid.xlsx
        │   └── ...
```

**Folder format:** `{ClientId}-{Month}-{Year}`  
Example: `5-3-2026` (Client 5, March 2026)

---

## Required Services

Make sure you have these services in the Application layer:

```csharp
// Interface
public interface IReportFileService
{
    Task<ReportFile> CreateAsync(ReportFile file);
    Task<ReportFile?> GetByIdAsync(int id);
    Task<List<ReportFile>> GetByReportIdAsync(int reportId);
    Task DeleteAsync(int id);
}

// Implementation (basic example)
public class ReportFileService : IReportFileService
{
    private readonly AppDbContext _context;

    public ReportFileService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ReportFile> CreateAsync(ReportFile file)
    {
        _context.ReportFiles.Add(file);
        await _context.SaveChangesAsync();
        return file;
    }

    public async Task<ReportFile?> GetByIdAsync(int id)
    {
        return await _context.ReportFiles.FindAsync(id);
    }

    public async Task<List<ReportFile>> GetByReportIdAsync(int reportId)
    {
        return await _context.ReportFiles
            .Where(f => f.ReportId == reportId)
            .ToListAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var file = await GetByIdAsync(id);
        if (file != null)
        {
            _context.ReportFiles.Remove(file);
            await _context.SaveChangesAsync();
        }
    }
}
```

---

## DbContext Configuration

Add to `AppDbContext.cs`:

```csharp
public DbSet<Report> Reports { get; set; }
public DbSet<ReportFile> ReportFiles { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // ... other configurations ...

    modelBuilder.Entity<Report>(entity =>
    {
        entity.ToTable("reports");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ClientId).HasColumnName("client_id");
        entity.Property(e => e.ReportType).HasColumnName("report_type").HasMaxLength(50);
        entity.Property(e => e.Month).HasColumnName("month");
        entity.Property(e => e.Year).HasColumnName("year");
        entity.Property(e => e.CreatedAt).HasColumnName("created_at");
        entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
        entity.Property(e => e.Status).HasColumnName("status").HasMaxLength(20);
        entity.Property(e => e.CreatedBy).HasColumnName("created_by").HasMaxLength(100);

        entity.HasOne(e => e.Client)
            .WithMany()
            .HasForeignKey(e => e.ClientId)
            .OnDelete(DeleteBehavior.Cascade);
    });

    modelBuilder.Entity<ReportFile>(entity =>
    {
        entity.ToTable("report_files");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ReportId).HasColumnName("report_id");
        entity.Property(e => e.FileName).HasColumnName("file_name").HasMaxLength(255);
        entity.Property(e => e.Extension).HasColumnName("extension").HasMaxLength(50);
        entity.Property(e => e.FilePath).HasColumnName("file_path").HasMaxLength(500);
        entity.Property(e => e.UploadedAt).HasColumnName("uploaded_at");

        entity.HasOne(e => e.Report)
            .WithMany(r => r.Files)
            .HasForeignKey(e => e.ReportId)
            .OnDelete(DeleteBehavior.Cascade);
    });
}
```

---

## Naming Convention Summary

### Entity Changes:
- `Reporte` → `Report`
- `ReporteArchivo` → `ReportFile`

### Property Pattern:
- Spanish (Removed) → English (New)
- `TipoReporte` → `ReportType`
- `Mes` → `Month`
- `Anio` → `Year`
- `FechaCreacion` → `CreatedAt`
- `FechaActualizacion` → `UpdatedAt`
- `Estado` → `Status`
- `UsuarioCreador` → `CreatedBy`
- `Nombre` → `FileName`
- `Archivos` → `Files`
- `ClienteId` → `ClientId`

### Service/Interface Pattern:
- `IReporteService` → `IReportService`
- Methods follow English naming: `GetReportsByClientAsync`, `CreateAsync`, etc.

---

## Testing

1. Run database migration
2. Build the project
3. Test creating a new report with multiple files
4. Verify files are saved in correct folder
5. Verify files can be downloaded
6. Test editing report and adding more files

---

## Important Notes

- ✅ **Full English Migration**: Database tables AND columns are now in English
- ✅ **Table names**: `reportes` → `reports`, `reporte_archivos` → `report_files`
- ✅ **Column names**: All columns renamed to English (see table above)
- ⚠️ **Breaking Change**: Old `reportes` table will be dropped
- ⚠️ **Data Backup**: Make sure to backup existing data before migration
- ⚠️ **Security**: Validate types of allowed files on server
- ⚠️ **Size**: Configure file size limit in `appsettings.json`
- ⚠️ **Names**: Files are saved with GUID to avoid collisions
- ⚠️ **Permissions**: Ensure `wwwroot/uploads` folder has write permissions
- ✅ **Cascade**: Deleting a report automatically deletes its files from DB
- ⚠️ **Cleanup**: Consider scheduled task to remove orphaned files
- ✅ **English**: All entity properties, methods, and parameters are now in English

---

## Libraries Used

- **Dropzone.js 5.9.3**: File upload plugin
- **Bootstrap 5**: Modal and button styles
- **jQuery**: Event handling and AJAX
- **DataTables**: Reports table

---

## Next Steps

1. ✅ Migrate database
2. ✅ Rename entities and properties to English
3. ⏳ Implement controller methods
4. ⏳ Create `IReportFileService` service
5. ⏳ Configure DbContext
6. ⏳ Test end-to-end functionality
7. ⏳ Add security validations
8. ⏳ Configure file size limits
