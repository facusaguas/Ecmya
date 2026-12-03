using EMCYA.Modulos.Proyecciones.Exportacion;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Motor;
using EMCYA.Modulos.Proyecciones.Persistencia;
using EMCYA.Modulos.Proyecciones.Reglas;
using EMCYA.Modulos.Proyecciones.Servicios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EMCYA.Modulos.Proyecciones.DependencyInjection;

public static class ProyeccionesServiceExtensions
{
    public static IServiceCollection AddProyecciones(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Registrar contexto de base de datos
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<ProyeccionesDbContext>(options =>
            options.UseNpgsql(connectionString));

        // Registrar servicios del módulo
        services.AddScoped<ClienteProyeccionService>();
        services.AddScoped<ProyeccionVistaService>();
        services.AddScoped<ExportadorProyeccionExcel>();
        
        // Registrar ReglasProyeccion como singleton (se carga una sola vez)
        services.AddSingleton(ReglasProyeccion.Cargar());
        
        // Registrar procesador de documentos y motor
        services.AddScoped<ProcesadorDocumentos>();
        services.AddScoped<MotorProyeccion>();

        // Registrar clasificador de documentos
        services.AddScoped<ClasificadorDocumentos>();

        return services;
    }
}
