using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Dominio;
using EMCYA.Modulos.Proyecciones.DTOs;
using EMCYA.Modulos.Proyecciones.Persistencia;
using EMCYA.Modulos.Proyecciones.Reglas;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Modulos.Proyecciones.Servicios;

/// <summary>
/// Servicio para obtener datos de proyecciones para vistas web.
/// </summary>
public class ProyeccionVistaService
{
    private readonly ProyeccionesDbContext _context;
    private readonly ReglasProyeccion _reglas;

    public ProyeccionVistaService(ProyeccionesDbContext context)
    {
        _context = context;
        _reglas = ReglasProyeccion.Cargar();
    }

    /// <summary>
    /// Obtiene la vista completa de la proyección de un ejercicio.
    /// </summary>
    public async Task<ProyeccionEjercicioDto?> ObtenerProyeccionAsync(int ejercicioId, CancellationToken ct = default)
    {
        var ejercicio = await _context.Ejercicios
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == ejercicioId, ct);

        if (ejercicio == null)
            return null;

        // Calcular los 12 meses del ejercicio
        var meses = Ejercicios.MesesDelEjercicio(ejercicio.AnioCierre, ejercicio.MesCierre);

        // Obtener las celdas del ejercicio
        var celdas = await _context.Celdas
            .AsNoTracking()
            .Where(c => c.EjercicioId == ejercicioId)
            .ToListAsync(ct);

        // Obtener nombres de documentos
        var documentoIds = celdas
            .Where(c => c.DocumentoId.HasValue)
            .Select(c => c.DocumentoId!.Value)
            .Distinct()
            .ToList();

        var documentos = await _context.Documentos
            .AsNoTracking()
            .Where(d => documentoIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.NombreParaMostrar, ct);

        // Mapear celdas a DTOs
        var celdasDto = celdas
            .Select(c => new CeldaDto
            {
                Periodo = c.Periodo,
                Columna = c.Columna,
                Importe = c.Importe,
                Origen = c.Origen.ToString(),
                DocumentoId = c.DocumentoId,
                Cuenta = c.Cuenta,
                Detalle = c.Detalle,
                ActualizadoEn = c.ActualizadoEn,
                ActualizadoPor = c.ActualizadoPor,
                NombreDocumento = c.DocumentoId.HasValue && documentos.ContainsKey(c.DocumentoId.Value)
                    ? documentos[c.DocumentoId.Value]
                    : null
            })
            .ToList();

        // Organizar celdas por período y columna
        var celdasPorPeriodo = new Dictionary<DateOnly, Dictionary<string, CeldaDto?>>();
        
        foreach (var mes in meses)
        {
            var periodo = new DateOnly(mes.Anio, mes.Mes, 1);
            celdasPorPeriodo[periodo] = new Dictionary<string, CeldaDto?>();
        }

        foreach (var celda in celdasDto)
        {
            if (!celdasPorPeriodo.ContainsKey(celda.Periodo))
                celdasPorPeriodo[celda.Periodo] = new Dictionary<string, CeldaDto?>();

            celdasPorPeriodo[celda.Periodo][celda.Columna] = celda;
        }

        // Obtener columnas
        var columnasDto = _reglas.Columnas
            .Select(c => new ColumnaDto
            {
                Codigo = c.Codigo,
                Destino = c.Destino,
                Titulo = c.Titulo,
                Cuenta = c.Cuenta,
                SoloCierre = c.SoloCierre,
                Estado = c.Estado
            })
            .ToList();

        // Calcular totales por columna
        var totales = new Dictionary<string, decimal>();
        foreach (var col in columnasDto)
        {
            var totalColumna = celdasDto
                .Where(c => c.Columna == col.Codigo && c.Importe.HasValue)
                .Sum(c => c.Importe!.Value);
            
            totales[col.Codigo] = totalColumna;
        }

        // Mapear ejercicio a DTO
        var ejercicioDto = new EjercicioDto
        {
            Id = ejercicio.Id,
            ClientId = ejercicio.ClientId,
            AnioCierre = ejercicio.AnioCierre,
            MesCierre = ejercicio.MesCierre,
            Nombre = ejercicio.Nombre,
            Estado = ejercicio.Estado.ToString(),
            CreadoEn = ejercicio.CreadoEn,
            CreadoPor = ejercicio.CreadoPor,
            CerradoEn = ejercicio.CerradoEn,
            CerradoPor = ejercicio.CerradoPor
        };

        return new ProyeccionEjercicioDto
        {
            Ejercicio = ejercicioDto,
            Meses = meses.ToList(),
            Columnas = columnasDto,
            Celdas = celdasPorPeriodo,
            Totales = totales
        };
    }
}
