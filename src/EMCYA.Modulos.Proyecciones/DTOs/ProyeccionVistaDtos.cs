using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.DTOs;

/// <summary>
/// Vista completa de una proyección para el ejercicio.
/// </summary>
public sealed class ProyeccionEjercicioDto
{
    /// <summary>Información del ejercicio.</summary>
    public required EjercicioDto Ejercicio { get; init; }

    /// <summary>Los 12 meses del ejercicio en orden (julio a junio si cierre en junio).</summary>
    public required List<Periodo> Meses { get; init; }

    /// <summary>Columnas de la proyección (código, título, estado).</summary>
    public required List<ColumnaDto> Columnas { get; init; }

    /// <summary>Celdas por período y columna: [periodo][codigo_columna] = celda.</summary>
    public required Dictionary<DateOnly, Dictionary<string, CeldaDto?>> Celdas { get; init; }

    /// <summary>Totales por columna.</summary>
    public required Dictionary<string, decimal> Totales { get; init; }
}

/// <summary>
/// Información resumida del ejercicio.
/// </summary>
public sealed class EjercicioDto
{
    public required int Id { get; init; }
    public required int ClientId { get; init; }
    public required int AnioCierre { get; init; }
    public required int MesCierre { get; init; }
    public required string Nombre { get; init; }
    public required string Estado { get; init; }
    public required DateTime CreadoEn { get; init; }
    public string? CreadoPor { get; init; }
    public DateTime? CerradoEn { get; init; }
    public string? CerradoPor { get; init; }
}

/// <summary>
/// Información de una columna de la proyección.
/// </summary>
public sealed class ColumnaDto
{
    public required string Codigo { get; init; }
    public required string Destino { get; init; }
    public required string Titulo { get; init; }
    public required string? Cuenta { get; init; }
    public required bool SoloCierre { get; init; }
    public required string Estado { get; init; }
}

/// <summary>
/// Una celda de la proyección (período × columna).
/// </summary>
public sealed class CeldaDto
{
    public required DateOnly Periodo { get; init; }
    public required string Columna { get; init; }
    public required decimal? Importe { get; init; }
    public required string Origen { get; init; }
    public int? DocumentoId { get; init; }
    public string? Cuenta { get; init; }
    public string? Detalle { get; init; }
    public required DateTime ActualizadoEn { get; init; }
    public string? ActualizadoPor { get; init; }

    /// <summary>Nombre del documento que originó esta celda (si existe).</summary>
    public string? NombreDocumento { get; init; }
}
