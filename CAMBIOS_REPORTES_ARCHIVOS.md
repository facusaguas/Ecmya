# Modificaciones al Sistema de Reportes - Múltiples Archivos

## Fecha
11 de Agosto, 2026

## Descripción General
Se modificó el sistema de reportes para soportar múltiples archivos adjuntos por reporte, eliminando los campos obsoletos `Observaciones`, `ArchivoUrl` y `MontoTotal`.

---

## Cambios Realizados

### 1. Base de Datos

#### Scripts SQL Creados:
- **`database/modify_reportes_table.sql`**: Elimina columnas obsoletas
- **`database/create_reporte_archivos_table.sql`**: Crea la nueva tabla de archivos
- **`database/migration_reportes_con_archivos.sql`**: Script consolidado de migración

#### Ejecutar la migración:
```bash
psql -U postgres -d emcya_db -f database/migration_reportes_con_archivos.sql
```

#### Cambios en la tabla `reportes`:
- ❌ Eliminadas: `observaciones`, `archivo_url`, `monto_total`
- ✅ Mantiene: `id`, `client_id`, `tipo_reporte`, `mes`, `anio`, `fecha_creacion`, `fecha_actualizacion`, `estado`, `usuario_creador`

#### Nueva tabla `reporte_archivos`:
```sql
- id (SERIAL PRIMARY KEY)
- reporte_id (INT) → FK a reportes(id)
- nombre (VARCHAR(255))
- extension (VARCHAR(50))
- path (VARCHAR(500))
- fecha_subida (TIMESTAMPTZ)
```

---

### 2. Entidades del Dominio

#### `src/EMCYA.Domain/Entities/Reporte.cs`
- Eliminados: `Observaciones`, `ArchivoUrl`, `MontoTotal`
- Agregado: `ICollection<ReporteArchivo> Archivos`

#### `src/EMCYA.Domain/Entities/ReporteArchivo.cs` (NUEVO)
- Nueva entidad para representar archivos adjuntos

---

### 3. DTOs de Aplicación

#### `src/EMCYA.Application/DTOs/ReporteDtos.cs`
- **ReporteListDto**: Agregado `List<ReporteArchivoDto> Archivos`
- **ReporteDetalleDto**: Agregado `List<ReporteArchivoDto> Archivos`, eliminados campos obsoletos
- **ReporteFormDto**: Eliminados campos obsoletos
- **ReporteArchivoDto**: Nuevo DTO para archivos

---

### 4. Vista Web

#### `src/EMCYA.Web/Views/Salarios/Reportes.cshtml`

**Cambios en la interfaz:**
- ✅ Integración de **Dropzone.js** para carga múltiple de archivos
- ✅ Lista visual de archivos con iconos según tipo
- ✅ Botones para eliminar archivos antes de subir
- ✅ Sección de archivos existentes con botones de descarga
- ❌ Eliminados: campos de Monto Total, URL de Archivo y Observaciones

**Nueva columna en tabla:**
- Reemplaza "Monto Total" por "Archivos" mostrando cantidad de archivos adjuntos

---

## Implementación en el Controlador (PENDIENTE)

Deberás actualizar el controlador `SalariosController` con los siguientes métodos:

### Método CreateReporte / UpdateReporte

```csharp
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> CreateReporte(ReporteFormDto dto, List<IFormFile> Archivos)
{
    if (!ModelState.IsValid)
        return BadRequest(ModelState);

    try
    {
        // 1. Crear el reporte
        var reporte = new Reporte
        {
            ClientId = dto.ClienteId,
            TipoReporte = dto.TipoReporte,
            Mes = dto.Mes,
            Anio = dto.Anio,
            Estado = dto.Estado,
            FechaCreacion = DateTime.Now,
            UsuarioCreador = User.Identity?.Name
        };

        await _reporteService.CreateAsync(reporte);

        // 2. Procesar archivos si existen
        if (Archivos != null && Archivos.Count > 0)
        {
            // Crear carpeta: wwwroot/uploads/reportes/{clientId}-{mes}-{anio}
            string folderPath = Path.Combine(
                _webHostEnvironment.WebRootPath,
                "uploads",
                "reportes",
                $"{dto.ClienteId}-{dto.Mes}-{dto.Anio}"
            );

            // Crear directorio si no existe
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            // Guardar cada archivo
            foreach (var archivo in Archivos)
            {
                if (archivo.Length > 0)
                {
                    // Generar nombre único para evitar sobrescrituras
                    string fileName = Path.GetFileNameWithoutExtension(archivo.FileName);
                    string extension = Path.GetExtension(archivo.FileName);
                    string uniqueFileName = $"{fileName}_{Guid.NewGuid()}{extension}";
                    string filePath = Path.Combine(folderPath, uniqueFileName);

                    // Guardar archivo físicamente
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await archivo.CopyToAsync(stream);
                    }

                    // Guardar registro en base de datos
                    var reporteArchivo = new ReporteArchivo
                    {
                        ReporteId = reporte.Id,
                        Nombre = archivo.FileName,
                        Extension = extension,
                        Path = $"/uploads/reportes/{dto.ClienteId}-{dto.Mes}-{dto.Anio}/{uniqueFileName}",
                        FechaSubida = DateTime.Now
                    };

                    await _reporteArchivoService.CreateAsync(reporteArchivo);
                }
            }
        }

        return Ok(new { message = "Reporte creado exitosamente", id = reporte.Id });
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error al crear el reporte: {ex.Message}");
    }
}
```

### Método DownloadFile

```csharp
[HttpGet]
public async Task<IActionResult> DownloadFile(int id)
{
    try
    {
        var archivo = await _reporteArchivoService.GetByIdAsync(id);
        
        if (archivo == null)
            return NotFound("Archivo no encontrado");

        string fullPath = Path.Combine(_webHostEnvironment.WebRootPath, archivo.Path.TrimStart('/'));

        if (!System.IO.File.Exists(fullPath))
            return NotFound("El archivo físico no existe");

        var memory = new MemoryStream();
        using (var stream = new FileStream(fullPath, FileMode.Open))
        {
            await stream.CopyToAsync(memory);
        }
        memory.Position = 0;

        var contentType = GetContentType(archivo.Extension);
        return File(memory, contentType, archivo.Nombre);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error al descargar el archivo: {ex.Message}");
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

### Método GetReportesByCliente (actualizar)

```csharp
[HttpGet]
public async Task<IActionResult> GetReportesByCliente(int clienteId, int? mes, int? anio, string? tipoReporte)
{
    try
    {
        var reportes = await _reporteService.GetByClienteAsync(clienteId, mes, anio, tipoReporte);
        
        var result = reportes.Select(r => new ReporteListDto
        {
            Id = r.Id,
            ClienteId = r.ClientId,
            TipoReporte = r.TipoReporte,
            Mes = r.Mes,
            Anio = r.Anio,
            FechaCreacion = r.FechaCreacion,
            Estado = r.Estado,
            Archivos = r.Archivos.Select(a => new ReporteArchivoDto
            {
                Id = a.Id,
                ReporteId = a.ReporteId,
                Nombre = a.Nombre,
                Extension = a.Extension,
                Path = a.Path,
                FechaSubida = a.FechaSubida
            }).ToList()
        });

        return Ok(result);
    }
    catch (Exception ex)
    {
        return StatusCode(500, $"Error al obtener reportes: {ex.Message}");
    }
}
```

---

## Estructura de Carpetas para Archivos

Los archivos se guardarán en:
```
wwwroot/
└── uploads/
    └── reportes/
        ├── {clientId}-{mes}-{anio}/
        │   ├── archivo1_guid.pdf
        │   ├── archivo2_guid.xlsx
        │   └── ...
```

**Formato de carpeta:** `{IdCliente}-{Mes}-{Año}`  
Ejemplo: `5-3-2026` (Cliente 5, Marzo 2026)

---

## Servicios Requeridos

Asegúrate de tener estos servicios en la capa de Application:

```csharp
// Interface
public interface IReporteArchivoService
{
    Task<ReporteArchivo> CreateAsync(ReporteArchivo archivo);
    Task<ReporteArchivo?> GetByIdAsync(int id);
    Task<List<ReporteArchivo>> GetByReporteIdAsync(int reporteId);
    Task DeleteAsync(int id);
}

// Implementación (ejemplo básico)
public class ReporteArchivoService : IReporteArchivoService
{
    private readonly AppDbContext _context;

    public ReporteArchivoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ReporteArchivo> CreateAsync(ReporteArchivo archivo)
    {
        _context.ReporteArchivos.Add(archivo);
        await _context.SaveChangesAsync();
        return archivo;
    }

    public async Task<ReporteArchivo?> GetByIdAsync(int id)
    {
        return await _context.ReporteArchivos.FindAsync(id);
    }

    public async Task<List<ReporteArchivo>> GetByReporteIdAsync(int reporteId)
    {
        return await _context.ReporteArchivos
            .Where(a => a.ReporteId == reporteId)
            .ToListAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var archivo = await GetByIdAsync(id);
        if (archivo != null)
        {
            _context.ReporteArchivos.Remove(archivo);
            await _context.SaveChangesAsync();
        }
    }
}
```

---

## Configuración de DbContext

Agregar en `AppDbContext.cs`:

```csharp
public DbSet<ReporteArchivo> ReporteArchivos { get; set; }

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // ... otras configuraciones ...

    modelBuilder.Entity<ReporteArchivo>(entity =>
    {
        entity.ToTable("reporte_archivos");
        entity.HasKey(e => e.Id);
        entity.Property(e => e.Id).HasColumnName("id");
        entity.Property(e => e.ReporteId).HasColumnName("reporte_id");
        entity.Property(e => e.Nombre).HasColumnName("nombre").HasMaxLength(255);
        entity.Property(e => e.Extension).HasColumnName("extension").HasMaxLength(50);
        entity.Property(e => e.Path).HasColumnName("path").HasMaxLength(500);
        entity.Property(e => e.FechaSubida).HasColumnName("fecha_subida");

        entity.HasOne(e => e.Reporte)
            .WithMany(r => r.Archivos)
            .HasForeignKey(e => e.ReporteId)
            .OnDelete(DeleteBehavior.Cascade);
    });
}
```

---

## Testing

1. Ejecutar migración de base de datos
2. Compilar el proyecto
3. Probar crear un nuevo reporte con múltiples archivos
4. Verificar que los archivos se guardan en la carpeta correcta
5. Verificar que se pueden descargar los archivos
6. Probar editar reporte y agregar más archivos

---

## Notas Importantes

- ⚠️ **Seguridad**: Validar tipos de archivo permitidos en el servidor
- ⚠️ **Tamaño**: Configurar límite de tamaño de archivo en `appsettings.json`
- ⚠️ **Nombres**: Los archivos se guardan con GUID para evitar colisiones
- ⚠️ **Permisos**: Asegurar que la carpeta `wwwroot/uploads` tenga permisos de escritura
- ✅ **Cascada**: Al eliminar un reporte, se eliminan automáticamente sus archivos de la BD
- ⚠️ **Limpieza**: Considerar tarea programada para eliminar archivos huérfanos

---

## Librerías Utilizadas

- **Dropzone.js 5.9.3**: Plugin de carga de archivos
- **Bootstrap 5**: Estilos del modal y botones
- **jQuery**: Manejo de eventos y AJAX
- **DataTables**: Tabla de reportes

---

## Próximos Pasos

1. ✅ Migrar base de datos
2. ⏳ Implementar métodos en el controlador
3. ⏳ Crear servicio `IReporteArchivoService`
4. ⏳ Configurar DbContext
5. ⏳ Probar funcionalidad end-to-end
6. ⏳ Agregar validaciones de seguridad
7. ⏳ Configurar límites de tamaño de archivo
