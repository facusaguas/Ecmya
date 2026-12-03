using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Security.Cryptography;
using System.Text;

namespace EMCYA.Modulos.Proyecciones.Lectores.Bancos;

/// <summary>
/// Clase base para todos los lectores de extractos bancarios.
/// Proporciona utilidades comunes para extracción de datos y validación de CBU.
/// </summary>
public abstract class LectorBancoBase
{
    protected abstract string NombreBanco { get; }

    /// <summary>
    /// Lee un extracto bancario y extrae la información relevante.
    /// </summary>
    public abstract ResultadoBanco Leer(DocumentoTexto documento);

    /// <summary>
    /// Valida y normaliza un CBU.
    /// </summary>
    protected string? ValidarCbu(string? cbu)
    {
        if (string.IsNullOrWhiteSpace(cbu))
            return null;

        // Eliminar espacios y guiones
        var cbuLimpio = cbu.Replace(" ", "").Replace("-", "").Trim();

        // El CBU debe tener exactamente 22 dígitos
        if (cbuLimpio.Length != 22 || !cbuLimpio.All(char.IsDigit))
            return null;

        return cbuLimpio;
    }

    /// <summary>
    /// Genera una huella (hash) única para un movimiento bancario.
    /// Usada para detectar duplicados.
    /// </summary>
    protected string GenerarHuella(DateOnly fecha, string concepto, decimal importe)
    {
        var texto = $"{fecha:yyyy-MM-dd}|{concepto}|{importe:F2}";
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(texto));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>
    /// Intenta extraer el período del texto del extracto.
    /// Busca patrones comunes como "Período: MM/YYYY" o "MES: MM AÑO: YYYY".
    /// </summary>
    protected Periodo? ExtraerPeriodo(string texto)
    {
        var lineas = texto.NormalizarSaltos().Split('\n');

        foreach (var linea in lineas)
        {
            var lineaNormalizada = Texto.Normalizar(linea);

            // Patrón: Período: MM/YYYY o Periodo: MM/YYYY
            var matchPeriodo = System.Text.RegularExpressions.Regex.Match(
                lineaNormalizada,
                @"periodo[:\s]+(\d{1,2})[/\-](\d{4})",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            if (matchPeriodo.Success)
            {
                if (int.TryParse(matchPeriodo.Groups[1].Value, out int mes) &&
                    int.TryParse(matchPeriodo.Groups[2].Value, out int anio))
                {
                    return new Periodo(anio, mes);
                }
            }

            // Patrón: MES: MM AÑO: YYYY
            var matchMesAnio = System.Text.RegularExpressions.Regex.Match(
                lineaNormalizada,
                @"mes[:\s]+(\d{1,2})[^\d]+ano[:\s]+(\d{4})",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            if (matchMesAnio.Success)
            {
                if (int.TryParse(matchMesAnio.Groups[1].Value, out int mes) &&
                    int.TryParse(matchMesAnio.Groups[2].Value, out int anio))
                {
                    return new Periodo(anio, mes);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Detecta la moneda del extracto buscando indicadores en el texto.
    /// </summary>
    protected string DetectarMoneda(string texto)
    {
        var textoNormalizado = Texto.Normalizar(texto);

        // Buscar indicadores de dólares
        if (textoNormalizado.Contains("dolares") ||
            textoNormalizado.Contains("usd") ||
            textoNormalizado.Contains("us$") ||
            textoNormalizado.Contains("u$s"))
        {
            return "USD";
        }

        // Por defecto, pesos
        return "ARS";
    }

    /// <summary>
    /// Clasifica un movimiento bancario según su concepto.
    /// </summary>
    protected Dominio.CategoriaMov ClasificarMovimiento(string concepto)
    {
        var conceptoNormalizado = Texto.Normalizar(concepto);

        if (conceptoNormalizado.Contains("comision") || conceptoNormalizado.Contains("cargo"))
            return Dominio.CategoriaMov.Comision;

        if (conceptoNormalizado.Contains("interes") && !conceptoNormalizado.Contains("ganado"))
            return Dominio.CategoriaMov.Interes;

        if (conceptoNormalizado.Contains("interes") && conceptoNormalizado.Contains("ganado"))
            return Dominio.CategoriaMov.InteresGanado;

        if (conceptoNormalizado.Contains("prestamo") || conceptoNormalizado.Contains("cuota"))
            return Dominio.CategoriaMov.Prestamo;

        return Dominio.CategoriaMov.Otro;
    }
}
