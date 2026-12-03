using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Dominio;
using EMCYA.Modulos.Proyecciones.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Modulos.Proyecciones.Servicios;

/// <summary>
/// Servicio para la gestión de clientes y su configuración de proyecciones.
/// </summary>
public class ClienteProyeccionService
{
    private readonly ProyeccionesDbContext _context;

    public ClienteProyeccionService(ProyeccionesDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Obtiene un cliente de EMCYA por su CUIT.
    /// </summary>
    public async Task<ClienteEmcya?> ObtenerClientePorCuitAsync(Cuit cuit, CancellationToken ct = default)
    {
        return await _context.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Arca == cuit.Valor, ct);
    }

    /// <summary>
    /// Obtiene un cliente de EMCYA por su ID.
    /// </summary>
    public async Task<ClienteEmcya?> ObtenerClientePorIdAsync(int clientId, CancellationToken ct = default)
    {
        return await _context.Clientes
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == clientId, ct);
    }

    /// <summary>
    /// Obtiene la configuración de proyecciones de un cliente por su ID.
    /// </summary>
    public async Task<ClienteConfig?> ObtenerConfiguracionAsync(int clientId, CancellationToken ct = default)
    {
        return await _context.ClientesConfig
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
    }

    /// <summary>
    /// Obtiene o crea la configuración de proyecciones de un cliente.
    /// Si no existe, crea una configuración por defecto.
    /// </summary>
    public async Task<ClienteConfig> ObtenerOCrearConfiguracionAsync(
        int clientId,
        int? mesCierre = null,
        CancellationToken ct = default)
    {
        var config = await ObtenerConfiguracionAsync(clientId, ct);
        if (config != null)
            return config;

        // Crear configuración por defecto
        var ahora = DateTime.UtcNow;
        var mesActual = ahora.Month;
        
        // Determinar mes de cierre (diciembre por defecto si estamos antes de julio,
        // sino el mes actual - 6 para un ejercicio que ya empezó)
        var mesCierreFinal = mesCierre ?? (mesActual < 7 ? 12 : mesActual - 6);

        config = new ClienteConfig
        {
            ClientId = clientId,
            MesCierre = mesCierreFinal,
            CreadoEn = ahora
        };

        _context.ClientesConfig.Add(config);
        await _context.SaveChangesAsync(ct);

        return config;
    }

    /// <summary>
    /// Actualiza el mes de cierre de ejercicio de un cliente.
    /// </summary>
    public async Task ActualizarMesCierreAsync(
        int clientId,
        int mesCierre,
        CancellationToken ct = default)
    {
        if (mesCierre < 1 || mesCierre > 12)
            throw new ArgumentException("El mes de cierre debe estar entre 1 y 12", nameof(mesCierre));

        var config = await _context.ClientesConfig
            .FirstOrDefaultAsync(c => c.ClientId == clientId, ct);

        if (config == null)
            throw new InvalidOperationException($"No existe configuración para el cliente {clientId}");

        config.MesCierre = mesCierre;
        config.ActualizadoEn = DateTime.UtcNow;
        await _context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Obtiene todos los ejercicios de un cliente, ordenados del más reciente al más antiguo.
    /// </summary>
    public async Task<List<Ejercicio>> ObtenerEjerciciosAsync(
        int clientId,
        CancellationToken ct = default)
    {
        return await _context.Ejercicios
            .AsNoTracking()
            .Where(e => e.ClientId == clientId)
            .OrderByDescending(e => e.AnioCierre)
            .ThenByDescending(e => e.MesCierre)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Obtiene el ejercicio en curso para un cliente en una fecha determinada.
    /// </summary>
    public async Task<Ejercicio?> ObtenerEjercicioEnCursoAsync(
        int clientId,
        DateOnly? fecha = null,
        CancellationToken ct = default)
    {
        fecha ??= DateOnly.FromDateTime(DateTime.UtcNow);

        // Un ejercicio está en curso si la fecha cae dentro de su período
        var ejercicios = await _context.Ejercicios
            .AsNoTracking()
            .Where(e => e.ClientId == clientId && e.Estado == EstadoEjercicio.Abierto)
            .ToListAsync(ct);

        foreach (var ejercicio in ejercicios)
        {
            var (inicio, cierre) = CalcularFechasEjercicio(ejercicio);
            if (inicio <= fecha && fecha <= cierre)
                return ejercicio;
        }

        return null;
    }

    /// <summary>
    /// Obtiene o crea el ejercicio en curso para un cliente.
    /// Si no existe, crea el ejercicio según el mes de cierre configurado.
    /// </summary>
    public async Task<Ejercicio> ObtenerOCrearEjercicioEnCursoAsync(
        int clientId,
        DateOnly? fecha = null,
        string? usuarioEmail = null,
        CancellationToken ct = default)
    {
        fecha ??= DateOnly.FromDateTime(DateTime.UtcNow);

        var ejercicio = await ObtenerEjercicioEnCursoAsync(clientId, fecha, ct);
        if (ejercicio != null)
            return ejercicio;

        // Obtener configuración para saber el mes de cierre
        var config = await ObtenerConfiguracionAsync(clientId, ct);
        if (config == null || config.MesCierre == null)
            throw new InvalidOperationException(
                $"No existe configuración válida para el cliente {clientId}. " +
                "Debe crearse primero con ObtenerOCrearConfiguracionAsync.");

        // Calcular el año de cierre del ejercicio en curso
        var anioCierre = CalcularAnioCierre(fecha.Value, config.MesCierre.Value);

        ejercicio = new Ejercicio
        {
            ClientId = clientId,
            AnioCierre = anioCierre,
            MesCierre = config.MesCierre.Value,
            Nombre = $"Ejercicio {anioCierre}",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow,
            CreadoPor = usuarioEmail
        };

        _context.Ejercicios.Add(ejercicio);
        await _context.SaveChangesAsync(ct);

        return ejercicio;
    }

    /// <summary>
    /// Crea un nuevo ejercicio para un cliente.
    /// </summary>
    public async Task<Ejercicio> CrearEjercicioAsync(
        int clientId,
        int anioCierre,
        int mesCierre,
        string? nombre = null,
        string? usuarioEmail = null,
        CancellationToken ct = default)
    {
        if (mesCierre < 1 || mesCierre > 12)
            throw new ArgumentException("El mes de cierre debe estar entre 1 y 12", nameof(mesCierre));

        // Verificar si ya existe un ejercicio con el mismo año y mes de cierre
        var existente = await _context.Ejercicios
            .FirstOrDefaultAsync(
                e => e.ClientId == clientId && e.AnioCierre == anioCierre && e.MesCierre == mesCierre,
                ct);

        if (existente != null)
            throw new InvalidOperationException(
                $"Ya existe un ejercicio con cierre en {mesCierre}/{anioCierre} para el cliente {clientId}");

        var ejercicio = new Ejercicio
        {
            ClientId = clientId,
            AnioCierre = anioCierre,
            MesCierre = mesCierre,
            Nombre = nombre ?? $"Ejercicio {anioCierre}",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow,
            CreadoPor = usuarioEmail
        };

        _context.Ejercicios.Add(ejercicio);
        await _context.SaveChangesAsync(ct);

        return ejercicio;
    }

    /// <summary>
    /// Cierra un ejercicio.
    /// </summary>
    public async Task CerrarEjercicioAsync(
        int ejercicioId,
        string? usuarioEmail = null,
        CancellationToken ct = default)
    {
        var ejercicio = await _context.Ejercicios
            .FirstOrDefaultAsync(e => e.Id == ejercicioId, ct);

        if (ejercicio == null)
            throw new InvalidOperationException($"No existe el ejercicio {ejercicioId}");

        if (ejercicio.Estado == EstadoEjercicio.Cerrado)
            throw new InvalidOperationException($"El ejercicio {ejercicioId} ya está cerrado");

        ejercicio.Estado = EstadoEjercicio.Cerrado;
        ejercicio.CerradoEn = DateTime.UtcNow;
        ejercicio.CerradoPor = usuarioEmail;

        await _context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Lista todos los clientes activos de EMCYA.
    /// </summary>
    public async Task<List<ClienteEmcya>> ListarClientesActivosAsync(CancellationToken ct = default)
    {
        return await _context.Clientes
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Company ?? c.LastName)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Lista todos los clientes que tienen configuración de proyecciones.
    /// </summary>
    public async Task<List<(ClienteEmcya Cliente, ClienteConfig Config)>> ListarClientesConProyeccionesAsync(
        CancellationToken ct = default)
    {
        var configs = await _context.ClientesConfig
            .AsNoTracking()
            .ToListAsync(ct);

        var result = new List<(ClienteEmcya, ClienteConfig)>();

        foreach (var config in configs)
        {
            var cliente = await ObtenerClientePorIdAsync(config.ClientId, ct);
            if (cliente != null)
                result.Add((cliente, config));
        }

        return result.OrderBy(x => x.Item1.RazonSocial).ToList();
    }

    /// <summary>
    /// Calcula las fechas de inicio y cierre de un ejercicio.
    /// </summary>
    private static (DateOnly Inicio, DateOnly Cierre) CalcularFechasEjercicio(Ejercicio ejercicio)
    {
        var cierre = new DateOnly(ejercicio.AnioCierre, ejercicio.MesCierre, 
            DateTime.DaysInMonth(ejercicio.AnioCierre, ejercicio.MesCierre));
        
        var inicio = cierre.AddMonths(-11).AddDays(1 - cierre.Day);
        
        return (inicio, cierre);
    }

    /// <summary>
    /// Calcula el año de cierre del ejercicio en curso para una fecha determinada.
    /// </summary>
    private static int CalcularAnioCierre(DateOnly fecha, int mesCierre)
    {
        // Si estamos después del mes de cierre, el ejercicio cierra el año que viene
        // Si estamos antes o en el mes de cierre, el ejercicio cierra este año
        return fecha.Month > mesCierre ? fecha.Year + 1 : fecha.Year;
    }
}
