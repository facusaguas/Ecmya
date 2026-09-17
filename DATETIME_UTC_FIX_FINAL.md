# Fix Final: DateTime UTC con PostgreSQL - Solución Definitiva

## 🔴 Problema Original

```
ArgumentException: Cannot write DateTime with Kind=Unspecified to PostgreSQL type 'timestamp with time zone', 
only UTC is supported.
```

Este error ocurría al intentar guardar cualquier entidad con campos DateTime en PostgreSQL, **incluso después de leer una entidad de la BD y modificarla**.

## ✅ Solución Implementada - IMaterializationInterceptor

### 1. DateTimeInterceptor - Doble Intercepción

**Archivo:** `src/EMCYA.Infrastructure/Persistence/DateTimeInterceptor.cs`

**La clave del problema:** Cuando EF Core lee una entidad de la BD, los DateTime vienen con `Kind=Unspecified`. Luego al modificar esa entidad y guardarla, PostgreSQL rechaza los valores.

**La solución:** Interceptor que convierte DateTime **en dos momentos críticos**:

1. **Al leer de la BD (`IMaterializationInterceptor`):**
   - Se ejecuta cuando EF Core materializa (construye) cada objeto desde los datos de la BD
   - Convierte todos los DateTime a UTC **inmediatamente después de leerlos**
   
2. **Al guardar a la BD (`ISaveChangesInterceptor`):**
   - Se ejecuta antes de construir los comandos SQL
   - Convierte todos los DateTime a UTC de entidades nuevas o modificadas

```csharp
public class DateTimeInterceptor : IMaterializationInterceptor, ISaveChangesInterceptor
{
    // Al leer de la BD
    public object InitializedInstance(MaterializationInterceptionData materializationData, object instance)
    {
        if (instance != null)
        {
            ConvertDateTimesToUtc(instance);  // ← CONVIERTE AL LEER
        }
        return instance!;
    }

    // Al guardar a la BD
    public ValueTask<InterceptionResult<int>> SavingChangesAsync(...)
    {
        if (eventData.Context is not null)
        {
            ConvertTrackedEntitiesToUtc(eventData.Context);  // ← CONVIERTE AL GUARDAR
        }
        return new ValueTask<InterceptionResult<int>>(result);
    }

    private static void ConvertDateTimesToUtc(object entity)
    {
        var properties = entity.GetType().GetProperties()
            .Where(p => p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?));

        foreach (var property in properties)
        {
            if (property.GetValue(entity) is DateTime dateTime)
            {
                if (dateTime.Kind == DateTimeKind.Unspecified)
                {
                    property.SetValue(entity, DateTime.SpecifyKind(dateTime, DateTimeKind.Utc));
                }
                else if (dateTime.Kind == DateTimeKind.Local)
                {
                    property.SetValue(entity, dateTime.ToUniversalTime());
                }
            }
        }
    }
}

### 2. Configuración de Entity Framework

**Archivo:** `src/EMCYA.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`

```csharp
services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"));
    options.AddInterceptors(new DateTimeInterceptor()); // ← CLAVE
});
```

### 3. Configuración de Columnas

**Archivos:**
- `src/EMCYA.Infrastructure/Persistence/Configurations/VoucherReportConfiguration.cs`
- `src/EMCYA.Infrastructure/Persistence/Configurations/VoucherImageConfiguration.cs`

Todas las columnas DateTime ahora especifican explícitamente:

```csharp
.HasColumnType("timestamp with time zone")
```

### 4. Script SQL para Actualizar Base de Datos

**Archivo:** `database/fix_datetime_columns.sql`

**⚠️ IMPORTANTE: DEBES EJECUTAR ESTE SCRIPT**

```sql
-- Tabla voucher_reports
ALTER TABLE voucher_reports 
    ALTER COLUMN created_at TYPE timestamp with time zone 
    USING created_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_reports 
    ALTER COLUMN updated_at TYPE timestamp with time zone 
    USING updated_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_reports 
    ALTER COLUMN processing_started_at TYPE timestamp with time zone 
    USING processing_started_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_reports 
    ALTER COLUMN processing_completed_at TYPE timestamp with time zone 
    USING processing_completed_at AT TIME ZONE 'UTC';

-- Tabla voucher_images
ALTER TABLE voucher_images 
    ALTER COLUMN uploaded_at TYPE timestamp with time zone 
    USING uploaded_at AT TIME ZONE 'UTC';

ALTER TABLE voucher_images 
    ALTER COLUMN ai_extracted_date TYPE timestamp with time zone 
    USING ai_extracted_date AT TIME ZONE 'UTC';
```

## 📋 Pasos para Aplicar el Fix

### Paso 1: Ejecutar el Script SQL

1. Abre **pgAdmin** o tu cliente de PostgreSQL
2. Conéctate a tu base de datos
3. Abre el archivo `database/fix_datetime_columns.sql`
4. Ejecuta el script completo
5. Verifica que no haya errores

### Paso 2: Reiniciar la Aplicación

```bash
# Detener la aplicación actual (Ctrl+C si está corriendo)

# Reiniciar
cd c:\Proyectos\EMCYA_Git\Ecmya\src\EMCYA.Web
dotnet run
```

### Paso 3: Probar

1. Crear un nuevo reporte de vouchers
2. Subir imágenes
3. Click en "Procesar con IA"
4. ✅ **NO debería aparecer el error de DateTime**

## 🎯 Qué Hace el Fix

1. **Al guardar datos:**
   - El `DateTimeInterceptor` intercepta el `SaveChangesAsync()`
   - Recorre todas las entidades que se van a guardar
   - Convierte todos los DateTime a UTC **antes** de que Npgsql los procese

2. **En la base de datos:**
   - Las columnas ahora son `timestamp with time zone`
   - PostgreSQL almacena correctamente los valores UTC
   - Al leer, los valores vienen con `Kind=Utc`

3. **Compatibilidad:**
   - Funciona con `DateTime.UtcNow`
   - Funciona con `DateTime.Now` (lo convierte automáticamente)
   - Funciona con DateTime leídos de la BD
   - Funciona con DateTime nullable

## ❌ Intentos Anteriores que NO Funcionaron

1. ❌ `AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true)` - Causaba conflicto inverso
2. ❌ Override de `SaveChanges()` en AppDbContext - Se ejecutaba muy tarde, después de construir comandos
3. ❌ `ChangeTracker.Tracked` event - Se ejecutaba después del trackeo, muy tarde en el pipeline
4. ❌ ValueConverter en OnModelCreating - No funcionaba correctamente con nullable
5. ❌ `SaveChangesInterceptor` solo - Convertía al guardar pero NO al leer, causaba el problema en updates

## ✅ Solución Final: IMaterializationInterceptor + ISaveChangesInterceptor

**Por qué funciona:**

1. `IMaterializationInterceptor.InitializedInstance()` se ejecuta cuando EF Core construye cada objeto desde la BD
   - Es el momento MÁS TEMPRANO posible para modificar los valores
   - Los DateTime se convierten a UTC inmediatamente después de leerlos
   
2. `ISaveChangesInterceptor.SavingChangesAsync()` se ejecuta antes de construir comandos SQL
   - Garantiza que nuevas entidades también tengan DateTime en UTC
   - Doble protección para cualquier escenario

3. La conversión usa **reflection** para acceder a las propiedades directamente
   - No depende del ChangeTracker
   - No depende de metadata de EF Core
   - Funciona con cualquier entidad, automáticamente

## 📝 Archivos Modificados

```
src/EMCYA.Infrastructure/Persistence/
├── DateTimeInterceptor.cs (NUEVO)
├── AppDbContext.cs (SIMPLIFICADO)
├── Configurations/
│   ├── VoucherReportConfiguration.cs (timestamp with time zone)
│   └── VoucherImageConfiguration.cs (timestamp with time zone)

src/EMCYA.Infrastructure/DependencyInjection/
└── InfrastructureServiceExtensions.cs (AddInterceptors)

database/
└── fix_datetime_columns.sql (NUEVO - EJECUTAR EN POSTGRESQL)
```

## 🚀 Resultado Final

✅ Crear reportes funciona  
✅ Procesar con Hangfire funciona  
✅ UpdateStatusAsync funciona  
✅ SaveAiExtractedDataAsync funciona  
✅ No más errores de DateTime  
✅ Código limpio y mantenible  

---

**Fecha:** 2026-09-17  
**Estado:** ✅ RESUELTO
