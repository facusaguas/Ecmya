using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.Motor;

/// <summary>
/// Resultado de proyectar un documento: período y celdas con sus valores.
/// </summary>
public sealed class ResultadoProyeccion
{
    /// <summary>Período al que corresponden las celdas.</summary>
    public Periodo? Periodo { get; init; }

    /// <summary>
    /// Celdas proyectadas con sus valores.
    /// Clave: código de la columna (ej. "SALUD_PUBLICA", "BANCO").
    /// Valor: importe proyectado para ese período.
    /// </summary>
    public required Dictionary<string, decimal> Celdas { get; init; }

    /// <summary>Avisos o advertencias generadas durante la proyección.</summary>
    public required List<string> Avisos { get; init; }
}
