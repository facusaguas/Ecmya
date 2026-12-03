using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.Servicios;

/// <summary>
/// Resultado del procesamiento completo de un documento.
/// </summary>
public sealed class ResultadoProcesamiento
{
    /// <summary>Nombre del archivo procesado.</summary>
    public required string NombreArchivo { get; init; }

    /// <summary>Indica si el procesamiento fue exitoso.</summary>
    public bool Exitoso { get; set; }

    /// <summary>Tipo de documento identificado.</summary>
    public string? TipoDocumento { get; set; }

    /// <summary>Período extraído del documento.</summary>
    public Periodo? Periodo { get; set; }

    /// <summary>Cantidad de conceptos extraídos.</summary>
    public int ConceptosExtraidos { get; set; }

    /// <summary>Celdas proyectadas (código columna → importe).</summary>
    public Dictionary<string, decimal>? Celdas { get; set; }

    /// <summary>Avisos y advertencias del procesamiento.</summary>
    public required List<string> Avisos { get; init; }
}
