using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Dominio;

namespace EMCYA.Modulos.Proyecciones.Lectores.Bancos;

/// <summary>
/// Resultado de leer un extracto bancario.
/// </summary>
public sealed class ResultadoBanco
{
    /// <summary>Período del extracto (mes/año).</summary>
    public Periodo? Periodo { get; set; }

    /// <summary>CBU de 22 dígitos.</summary>
    public string Cbu { get; set; } = string.Empty;

    /// <summary>Moneda de la cuenta (ARS/USD).</summary>
    public string Moneda { get; set; } = "ARS";

    /// <summary>Nombre del banco.</summary>
    public string Banco { get; set; } = string.Empty;

    /// <summary>Título del bloque de cuenta (ej: "Cuenta Corriente en Pesos").</summary>
    public string? TituloBloque { get; set; }

    /// <summary>Débitos totales (cuenta 25.413).</summary>
    public decimal? Debitos25413 { get; set; }

    /// <summary>Créditos totales (cuenta 25.413).</summary>
    public decimal? Creditos25413 { get; set; }

    /// <summary>Total de comisiones del mes.</summary>
    public decimal? Comisiones { get; set; }

    /// <summary>Total de intereses debitados del mes.</summary>
    public decimal? Intereses { get; set; }

    /// <summary>Total de intereses ganados (acreditados) del mes.</summary>
    public decimal? InteresesGanados { get; set; }

    /// <summary>Saldo final del extracto.</summary>
    public decimal? SaldoFinal { get; set; }

    /// <summary>Movimientos individuales relevantes (comisiones, intereses, préstamos).</summary>
    public List<MovimientoBanco> Movimientos { get; set; } = new();

    /// <summary>Avisos de procesamiento.</summary>
    public List<string> Avisos { get; set; } = new();
}

/// <summary>
/// Movimiento bancario individual extraído del extracto.
/// </summary>
public sealed class MovimientoBanco
{
    public required DateOnly Fecha { get; init; }
    public required string Concepto { get; init; }
    public required decimal Importe { get; init; }
    public required CategoriaMov Categoria { get; init; }
}
