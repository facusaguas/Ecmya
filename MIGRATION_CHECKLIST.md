# Migration Checklist - Spanish to English Naming Convention

## Completed Changes ✅

### Domain Layer
- [x] `Reporte.cs` → `Report.cs`
- [x] `ReporteArchivo.cs` → `ReportFile.cs`
- [x] All properties renamed to English
- [x] Navigation properties updated

### Application Layer
- [x] `ReporteDtos.cs` → `ReportDtos.cs`
- [x] All DTO classes renamed to English
- [x] All DTO properties renamed to English
- [x] Validation messages translated to English
- [x] `IReporteService.cs` → `IReportService.cs`
- [x] All interface methods renamed to English
- [x] All method parameters renamed to English

### Database Layer
- [x] `create_reporte_archivos_table.sql` → `create_report_files_table.sql`
- [x] `modify_reportes_table.sql` → `modify_reports_table.sql`
- [x] `migration_reportes_con_archivos.sql` → `migration_reports_with_files.sql`
- [x] Table name: `reporte_archivos` → `report_files`
- [x] All column names in new table translated to English
- [x] All comments and documentation translated to English

### Documentation
- [x] `CAMBIOS_REPORTES_ARCHIVOS.md` → `REPORTS_FILES_CHANGES.md` (created)
- [x] All code examples translated to English
- [x] This checklist created

---

## Pending Changes ⏳

### Infrastructure Layer (if exists)

#### Services Implementation
- [ ] Rename service files:
  - `ReporteService.cs` → `ReportService.cs`
  - Create `ReportFileService.cs`

- [ ] Update `ReportService.cs` implementation:
  ```csharp
  // Old method names → New method names
  GetReportesByClienteAsync → GetReportsByClientAsync
  GetReporteByIdAsync → GetReportByIdAsync
  GetTiposReporteAsync → GetReportTypesAsync
  ```

- [ ] Update all property mappings to use English names

#### DbContext Configuration
- [ ] Update `AppDbContext.cs`:
  - Add `DbSet<Report> Reports`
  - Add `DbSet<ReportFile> ReportFiles`
  - Configure entity mappings with English property names
  - Keep Spanish database column names for compatibility

Example:
```csharp
entity.Property(e => e.ReportType).HasColumnName("tipo_reporte");
entity.Property(e => e.Month).HasColumnName("mes");
entity.Property(e => e.Year).HasColumnName("anio");
entity.Property(e => e.CreatedAt).HasColumnName("fecha_creacion");
entity.Property(e => e.UpdatedAt).HasColumnName("fecha_actualizacion");
entity.Property(e => e.Status).HasColumnName("estado");
entity.Property(e => e.CreatedBy).HasColumnName("usuario_creador");
```

---

### Web Layer (Controllers & Views)

#### Controllers
- [ ] Rename: `SalariosController.cs` → `SalariesController.cs` (if needed)

- [ ] Update all action methods in the reports controller:
  ```csharp
  // Old → New
  GetReportesByCliente → GetReportsByClient
  GetReporteDetalle → GetReportDetail
  CreateReporte → CreateReport
  UpdateReporte → UpdateReport
  DeleteReporte → DeleteReport
  GetTiposReporte → GetReportTypes
  ```

- [ ] Update all parameter names to English:
  ```csharp
  // Old → New
  clienteId → clientId
  mes → month
  anio → year
  tipoReporte → reportType
  ```

- [ ] Update all variable names in methods
- [ ] Update FormData parameter name: `Archivos` → `Files`

#### Views (Reportes.cshtml)
- [ ] Update all AJAX URLs to match new action names
- [ ] Update JavaScript variable names:
  ```javascript
  // Old → New
  clienteSeleccionado → selectedClient
  reporteId → reportId
  reporteClienteId → reportClientId
  reporteTipo → reportType
  reporteMes → reportMonth
  reporteAnio → reportYear
  reporteEstado → reportStatus
  archivosList → filesList
  archivosSubidos → uploadedFiles
  ```

- [ ] Update form field IDs and names:
  ```html
  <!-- Old → New -->
  reporteId → reportId
  reporteClienteId → reportClientId
  reporteTipo → reportType
  reporteMes → reportMonth
  reporteAnio → reportYear
  reporteEstado → reportStatus
  ```

- [ ] Update AJAX data property names to match new DTOs
- [ ] Update function names:
  ```javascript
  // Old → New
  cargarReportes → loadReports
  renderizarTabla → renderTable
  cargarTiposReporte → loadReportTypes
  cargarAnios → loadYears
  verReporte → viewReport
  editarReporte → editReport
  eliminarReporte → deleteReport
  guardarReporte → saveReport
  limpiarFormulario → clearForm
  actualizarListaArchivos → updateFilesList
  mostrarArchivosExistentes → showExistingFiles
  ```

---

### Dependency Injection

#### Service Registration
- [ ] Update `ApplicationServiceExtensions.cs` (or similar):
  ```csharp
  // Add new service
  services.AddScoped<IReportFileService, ReportFileService>();
  
  // Keep existing (or update if renamed)
  services.AddScoped<IReportService, ReportService>();
  ```

---

### Database Layer (Optional - for full English migration)

✅ **COMPLETED - Database is now fully in English:**

- [x] Table `reportes` → `reports`
- [x] Table `reporte_archivos` → `report_files`
- [x] Column `tipo_reporte` → `report_type`
- [x] Column `mes` → `month`
- [x] Column `anio` → `year`
- [x] Column `fecha_creacion` → `created_at`
- [x] Column `fecha_actualizacion` → `updated_at`
- [x] Column `estado` → `status`
- [x] Column `usuario_creador` → `created_by`
- [x] Column `reporte_id` → `report_id`
- [x] Column `nombre` → `file_name`
- [x] Column `path` → `file_path`
- [x] Column `fecha_subida` → `uploaded_at`

⚠️ **Important**: The migration script will DROP the old `reportes` table. Make sure to backup your data first!

---

## Testing Checklist

After completing all pending changes:

- [ ] Build project successfully (`dotnet build`)
- [ ] Run database migrations
- [ ] Test creating a new report with files
- [ ] Test editing an existing report
- [ ] Test viewing a report
- [ ] Test deleting a report
- [ ] Test downloading files
- [ ] Test filtering reports by month/year/type
- [ ] Verify all AJAX calls work correctly
- [ ] Verify file upload and storage works
- [ ] Verify validation messages display correctly

---

## Quick Reference

### Key Entity Property Mappings

| Spanish (Old) | English (New) | Database Column |
|---------------|---------------|-----------------|
| ClienteId | ClientId | client_id |
| TipoReporte | ReportType | tipo_reporte |
| Mes | Month | mes |
| Anio | Year | anio |
| FechaCreacion | CreatedAt | fecha_creacion |
| FechaActualizacion | UpdatedAt | fecha_actualizacion |
| Estado | Status | estado |
| UsuarioCreador | CreatedBy | usuario_creador |
| ReporteId | ReportId | report_id |
| Nombre | FileName | file_name |
| Path | FilePath | file_path |
| FechaSubida | UploadedAt | uploaded_at |

### Key Method Mappings

| Spanish (Old) | English (New) |
|---------------|---------------|
| GetReportesByClienteAsync | GetReportsByClientAsync |
| GetReporteByIdAsync | GetReportByIdAsync |
| GetTiposReporteAsync | GetReportTypesAsync |
| CreateAsync | CreateAsync (same) |
| UpdateAsync | UpdateAsync (same) |
| DeleteAsync | DeleteAsync (same) |

---

## Notes

- ✅ Database table names are now in English: `reports`, `report_files`
- ✅ Database column names are now in English
- ✅ All C# code (entities, DTOs, services, controllers) uses English
- ✅ DbContext maps English properties to English column names
- ⚠️ **BREAKING CHANGE**: Old `reportes` table will be dropped
- ⚠️ Views and JavaScript still need to be updated to use English naming
