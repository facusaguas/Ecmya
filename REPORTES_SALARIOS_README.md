# Módulo de Reportes de Sueldos - EMCYA

## Descripción
Este módulo permite gestionar reportes de sueldos para clientes del sistema EMCYA.

## Archivos Creados

### Backend

#### Controlador
- **`src/EMCYA.Web/Controllers/SalariosController.cs`**
  - Controlador principal para la gestión de reportes de sueldos
  - Acciones: Reportes (vista principal), GetReportesByCliente, GetReporteDetalle, CreateReporte, UpdateReporte, DeleteReporte, GetTiposReporte

#### DTOs
- **`src/EMCYA.Application/DTOs/ReporteDtos.cs`**
  - `ReporteListDto`: DTO para listado de reportes
  - `ReporteDetalleDto`: DTO para detalle completo de un reporte
  - `ReporteFormDto`: DTO para formulario de creación/edición
  - `TipoReporteDto`: DTO para tipos de reporte

#### Interfaces
- **`src/EMCYA.Application/Interfaces/IReporteService.cs`**
  - Interfaz del servicio de reportes con todos los métodos necesarios

#### Servicios
- **`src/EMCYA.Application/Services/ReporteService.cs`**
  - Implementación completa del servicio de reportes
  - Incluye filtrado por mes, año y tipo de reporte
  - CRUD completo de reportes

#### Entidades
- **`src/EMCYA.Domain/Entities/Reporte.cs`**
  - Entidad de dominio para reportes de sueldos
  - Propiedades: Id, ClientId, TipoReporte, Mes, Anio, FechaCreacion, FechaActualizacion, Observaciones, Estado, UsuarioCreador, ArchivoUrl, MontoTotal

#### Configuración EF
- **`src/EMCYA.Infrastructure/Persistence/Configurations/ReporteConfiguration.cs`**
  - Configuración de Entity Framework para la entidad Reporte
  - Define tabla, índices y relaciones

### Frontend

#### Vistas
- **`src/EMCYA.Web/Views/Salarios/Reportes.cshtml`**
  - Vista principal del módulo de reportes
  - Dropdown con buscador de clientes (Select2)
  - Grilla de reportes con DataTables
  - Filtros por mes, año y tipo de reporte
  - Modal para crear/editar/ver reportes
  - Diseño responsive con la estructura page-wrapper/page-settings

### Base de Datos
- **`database/create_reportes_table.sql`**
  - Script SQL para crear la tabla de reportes
  - Incluye constraints, índices y foreign keys

## Instalación

### 1. Ejecutar migración de base de datos

```sql
-- Ejecutar el script en tu base de datos MySQL/MariaDB
mysql -u usuario -p nombre_base_datos < database/create_reportes_table.sql
```

O manualmente ejecutar el contenido del archivo `database/create_reportes_table.sql`.

### 2. Compilar el proyecto

```bash
dotnet build
```

### 3. Ejecutar las migraciones de Entity Framework (si usas EF Migrations)

Si prefieres usar EF Migrations en lugar del script SQL:

```bash
cd src/EMCYA.Web
dotnet ef migrations add AddReportesTable
dotnet ef database update
```

## Uso

### Acceso al módulo

1. Navega al menú lateral **"Sueldos"**
2. Haz clic en el submenú **"Reportes"**

### Flujo de trabajo

1. **Seleccionar Cliente**: Usa el dropdown con buscador para seleccionar un cliente
2. **Cargar Reportes**: Presiona el botón "Cargar Reportes"
3. **Filtrar**: Usa los filtros de mes, año y tipo de reporte para refinar la búsqueda
4. **Crear Nuevo**: Presiona "Nuevo Reporte" para agregar un reporte
5. **Acciones**: Cada reporte tiene botones para:
   - 👁️ Ver (solo lectura)
   - ✏️ Editar
   - 🗑️ Eliminar

### Tipos de Reportes disponibles

- Reporte Mensual
- Aguinaldo
- Horas Extras
- Liquidación Final
- Vacaciones
- Licencia por Enfermedad
- Otros

### Estados de Reportes

- **Pendiente**: Estado inicial
- **En Revisión**: Reporte en proceso de revisión
- **Completado**: Reporte finalizado

## Características

### Frontend
- ✅ Dropdown de clientes con búsqueda (Select2)
- ✅ Grilla interactiva con DataTables
- ✅ Filtros por mes, año y tipo
- ✅ Modal para CRUD de reportes
- ✅ Diseño responsive
- ✅ Badges de estado con colores
- ✅ Formato de moneda argentino
- ✅ Validación de formularios

### Backend
- ✅ Arquitectura limpia (Domain, Application, Infrastructure, Web)
- ✅ Patrón Repository/Service
- ✅ DTOs para transferencia de datos
- ✅ Validación de modelos con Data Annotations
- ✅ Autorización por roles (Admin)
- ✅ Anti-forgery tokens en formularios
- ✅ Manejo de errores

## Estructura de Navegación

El módulo sigue la estructura de navegación del template con:

```
page-wrapper
└── page-settings
    ├── content-sidelink (menú lateral de sueldos)
    └── content (área principal)
```

## Personalización

### Agregar nuevos tipos de reporte

Edita el método `GetTiposReporteAsync()` en `ReporteService.cs`:

```csharp
public async Task<List<TipoReporteDto>> GetTiposReporteAsync()
{
    return await Task.FromResult(new List<TipoReporteDto>
    {
        new() { Codigo = "NUEVO_TIPO", Nombre = "Nombre del Tipo" },
        // ... otros tipos
    });
}
```

### Agregar nuevos estados

Los estados se manejan como strings. Asegúrate de actualizar:
1. El dropdown en el modal (Reportes.cshtml)
2. La función `getEstadoBadge()` para los colores
3. Los estilos CSS para los badges

## Dependencias

El proyecto utiliza:
- ASP.NET Core MVC
- Entity Framework Core
- Bootstrap 5
- jQuery
- Select2
- DataTables
- Feather Icons

## Notas Técnicas

- La tabla de reportes tiene relación con la tabla `clients` mediante `ClientId`
- Los reportes se eliminan en cascada cuando se elimina un cliente
- Las fechas se guardan en UTC pero se muestran en hora local
- El servicio incluye índices para optimizar las búsquedas frecuentes

## Próximos Pasos Sugeridos

1. Implementar carga de archivos para `ArchivoUrl`
2. Agregar exportación a Excel/PDF
3. Implementar notificaciones por email
4. Agregar gráficos y estadísticas
5. Implementar auditoría de cambios
6. Agregar permisos granulares por usuario

## Soporte

Para problemas o mejoras, contactar al equipo de desarrollo.
