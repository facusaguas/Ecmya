# Fix: DateTime UTC para PostgreSQL

## Problema

PostgreSQL con columnas `TIMESTAMPTZ` (timestamp with time zone) **solo acepta `DateTime` con `Kind=UTC`**.

**Error original:**
```
ArgumentException: Cannot write DateTime with Kind=Local to PostgreSQL type 'timestamp with time zone', only UTC is supported.
```

## Solución Aplicada ✅

Cambiados todos los `DateTime.Now` a `DateTime.UtcNow`:

### 1. **Report.cs** - Línea 12
```csharp
// ANTES:
public DateTime CreatedAt { get; set; } = DateTime.Now;

// DESPUÉS:
public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
```

### 2. **ReportFile.cs** - Línea 11
```csharp
// ANTES:
public DateTime UploadedAt { get; set; } = DateTime.Now;

// DESPUÉS:
public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
```

### 3. **ReportService.cs** - Línea 107 (CreateAsync)
```csharp
// ANTES:
CreatedAt = DateTime.Now,

// DESPUÉS:
CreatedAt = DateTime.UtcNow,
```

### 4. **ReportService.cs** - Línea 136 (UpdateAsync)
```csharp
// ANTES:
report.UpdatedAt = DateTime.Now;

// DESPUÉS:
report.UpdatedAt = DateTime.UtcNow;
```

---

## ¿Por Qué UTC?

| Aspecto | DateTime.Now (Local) | DateTime.UtcNow ✅ |
|---------|---------------------|-------------------|
| **Kind** | Local | UTC |
| **Zona Horaria** | Depende del servidor | Universal |
| **PostgreSQL TIMESTAMPTZ** | ❌ Rechazado | ✅ Aceptado |
| **Consistencia** | Varía por ubicación | Siempre igual |
| **Best Practice** | No recomendado | ✅ Recomendado |

---

## Diferencia de Tiempo

```csharp
// En Argentina (UTC-3):
DateTime.Now    → 2026-08-11 14:30:00 (Kind=Local)
DateTime.UtcNow → 2026-08-11 17:30:00 (Kind=UTC)

// PostgreSQL guarda:
// DateTime.Now    → ERROR ❌
// DateTime.UtcNow → 2026-08-11 17:30:00+00 ✅
```

---

## Cómo Mostrar en Zona Local

Si necesitas mostrar en la zona horaria del usuario:

### En C# (Backend):
```csharp
// Convertir de UTC a zona local del servidor
var localTime = report.CreatedAt.ToLocalTime();

// O especificar zona horaria:
var argentinaTime = TimeZoneInfo.ConvertTimeFromUtc(
    report.CreatedAt, 
    TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time")
);
```

### En JavaScript (Frontend):
```javascript
// JavaScript automáticamente convierte a zona local del navegador
const date = new Date(report.createdAt); // UTC string desde API
console.log(date.toLocaleString()); // Muestra en zona local del usuario
```

### En Razor View:
```csharp
@{
    var localTime = Model.CreatedAt.ToLocalTime();
}
<span>@localTime.ToString("dd/MM/yyyy HH:mm")</span>
```

---

## Verificación

Después de este fix, el guardar reportes debería funcionar:

```csharp
// Esto ahora funciona:
var report = new Report
{
    ClientId = 1,
    ReportType = "MONTHLY",
    Month = 8,
    Year = 2026,
    CreatedAt = DateTime.UtcNow,  // ✅ Kind=UTC
    Status = "Pending"
};

await _db.Reports.AddAsync(report);
await _db.SaveChangesAsync();  // ✅ Sin errores
```

---

## Testing

Para probar que funciona:

```sql
-- En PostgreSQL, verificar que se guardó correctamente:
SELECT id, created_at, updated_at 
FROM reports 
ORDER BY created_at DESC 
LIMIT 5;

-- Resultado esperado:
-- created_at será UTC: 2026-08-11 17:30:00+00
```

---

## Regla General

**Para cualquier proyecto con PostgreSQL:**

```csharp
❌ NUNCA usar:    DateTime.Now
✅ SIEMPRE usar:  DateTime.UtcNow
```

**Excepción:** Solo usa `DateTime.Now` si la columna es `TIMESTAMP` (sin time zone), pero esto NO es recomendado.

---

## Archivos Modificados

1. ✅ `src/EMCYA.Domain/Entities/Report.cs`
2. ✅ `src/EMCYA.Domain/Entities/ReportFile.cs`
3. ✅ `src/EMCYA.Application/Services/ReportService.cs`

---

## Estado

✅ **CORREGIDO** - El error de DateTime ya no debería ocurrir.

**Próximos pasos:**
1. Reinicia la aplicación si está corriendo
2. Ejecuta `database/EXECUTE_IN_PGADMIN.sql` si no lo hiciste
3. Prueba crear un reporte desde la interfaz
4. Verifica que se guarde sin errores

---

## Recursos

- [Npgsql DateTime Handling](https://www.npgsql.org/doc/types/datetime.html)
- [PostgreSQL TIMESTAMPTZ](https://www.postgresql.org/docs/current/datatype-datetime.html)
- [Best Practices: UTC in Databases](https://stackoverflow.com/questions/2532729/daylight-saving-time-and-time-zone-best-practices)
