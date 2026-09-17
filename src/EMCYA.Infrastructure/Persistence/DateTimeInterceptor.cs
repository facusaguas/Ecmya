using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EMCYA.Infrastructure.Persistence;

/// <summary>
/// Interceptor que convierte automáticamente todos los DateTime a UTC 
/// tanto al leer como al escribir en la base de datos
/// </summary>
public class DateTimeInterceptor : IMaterializationInterceptor, ISaveChangesInterceptor
{
    // ========== AL LEER DE LA BASE DE DATOS ==========
    
    public object InitializedInstance(MaterializationInterceptionData materializationData, object instance)
    {
        if (instance != null)
        {
            ConvertDateTimesToUtc(instance);
        }
        return instance!;
    }

    // ========== AL GUARDAR EN LA BASE DE DATOS ==========
    
    public ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            ConvertTrackedEntitiesToUtc(eventData.Context);
        }
        
        return new ValueTask<InterceptionResult<int>>(result);
    }

    public InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            ConvertTrackedEntitiesToUtc(eventData.Context);
        }
        
        return result;
    }

    // ========== MÉTODOS DE CONVERSIÓN ==========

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

    private static void ConvertTrackedEntitiesToUtc(DbContext context)
    {
        var entries = context.ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            ConvertDateTimesToUtc(entry.Entity);
        }
    }
}
