using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Resultado de leer un documento: período, tipo y conceptos extraídos.
/// </summary>
public sealed class ResultadoLectura
{
    /// <summary>Tipo de documento identificado.</summary>
    public required string Tipo { get; init; }

    /// <summary>Período del documento (mes y año).</summary>
    public Periodo? Periodo { get; init; }

    /// <summary>
    /// Conceptos extraídos del documento.
    /// Clave: código del concepto (ej. "SP_TOTAL", "BANCO_GALICIA_SALDO").
    /// Valor: importe extraído.
    /// </summary>
    public required Dictionary<string, decimal> Conceptos { get; init; }

    /// <summary>Avisos o advertencias generadas durante la lectura.</summary>
    public List<string> Avisos { get; init; } = [];
}
