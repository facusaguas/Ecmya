using System.Globalization;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Comun;

/// <summary>
/// Importes en los formatos que traen los documentos y los que tipea el usuario.
/// <see cref="Importes"/> y <see cref="DesdeDocumento"/> replican lectores.numeros / a_numero del sistema Python,
/// para que los dos sistemas tomen el mismo importe del mismo renglón.
/// </summary>
public static partial class NumeroAr
{
    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-AR");

    // Igual que lectores.NUMERO: 1.234.567,89 | 1,234,567.89 | 1234567.89 | (1.234,56) | -$ 1.234,56 | 12.074,21-
    // No toma números seguidos de % (alícuotas) ni números sin decimales (códigos, cantidades).
    [GeneratedRegex(
        @"(?<![\w.,])" +
        @"(\(?-?\$?\s?-?(?:[0-9]{1,3}(?:\.[0-9]{3})+|[0-9]+),[0-9]{1,2}\)?" +
        @"|\(?-?\$?\s?-?[0-9]{1,3}(?:,[0-9]{3})+\.[0-9]{2}\)?" +
        @"|\(?-?\$?\s?-?[0-9]+\.[0-9]{2}\)?)" +
        @"(-(?![0-9]))?" +
        @"(?![0-9%]|\s?%)",
        RegexOptions.CultureInvariant)]
    private static partial Regex NumeroRx();

    [GeneratedRegex(@"(?i)(u\$s|usd)(?=[0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex MonedaPegadaRx();

    /// <summary>Importes que aparecen en un texto, como aparecen escritos (con el signo final pegado si lo hay).</summary>
    public static IReadOnlyList<string> Importes(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return [];
        texto = texto.Replace('\u2212', '-').Replace('\u2013', '-');       // signos menos "raros" (Credicoop)
        texto = MonedaPegadaRx().Replace(texto, "$1 ");                    // "USD0,00" (cuentas en dólares)
        var res = new List<string>();
        foreach (Match m in NumeroRx().Matches(texto))
            res.Add(m.Groups[1].Value + m.Groups[2].Value);
        return res;
    }

    /// <summary>
    /// Convierte un importe tal como lo encontró <see cref="Importes"/>. Si tiene coma y punto, el último
    /// separador es el decimal; si solo tiene coma, la coma es decimal; si solo tiene punto, el punto es decimal.
    /// Negativo si está entre paréntesis o tiene un signo menos (adelante o al final).
    /// </summary>
    public static decimal DesdeDocumento(string? importe)
    {
        var s = (importe ?? string.Empty).Trim()
            .Replace("$", string.Empty).Replace(" ", string.Empty)
            .Replace('\u2212', '-').Replace('\u2013', '-');
        if (s.Length == 0) return 0m;
        var negativo = (s.StartsWith('(') && s.EndsWith(')')) || s.Contains('-');
        s = s.Trim('(', ')').Replace("-", string.Empty);
        if (s.Contains(',') && s.Contains('.'))
            s = s.LastIndexOf('.') > s.LastIndexOf(',')
                ? s.Replace(",", string.Empty)                          // 1,234,567.89
                : s.Replace(".", string.Empty).Replace(',', '.');       // 1.234.567,89
        else if (s.Contains(','))
            s = s.Replace(".", string.Empty).Replace(',', '.');
        var valor = decimal.Parse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        return negativo ? -valor : valor;
    }

    /// <summary>
    /// Importe tipeado por el usuario: acepta <c>9875650,50</c>, <c>9.875.650,50</c> y <c>9875650.50</c>.
    /// Un único punto seguido de 1 o 2 dígitos es decimal; si no, los puntos separan miles.
    /// Devuelve false si el texto no es un importe.
    /// </summary>
    public static bool TryParsearIngresado(string? texto, out decimal valor)
    {
        valor = 0m;
        var s = (texto ?? string.Empty).Trim().Replace("$", string.Empty).Replace(" ", string.Empty);
        if (s.Length == 0) return false;
        var negativo = s.StartsWith('-');
        if (negativo) s = s[1..];
        if (s.Length == 0 || !s.All(c => char.IsAsciiDigit(c) || c is '.' or ',')) return false;

        string normalizado;
        var comas = s.Count(c => c == ',');
        var puntos = s.Count(c => c == '.');
        if (comas > 1) return false;
        if (comas == 1)
        {
            var partes = s.Split(',');
            if (partes[1].Length == 0 || partes[1].Contains('.')) return false;
            if (puntos > 0 && !MilesConPunto(partes[0])) return false;
            normalizado = partes[0].Replace(".", string.Empty) + "." + partes[1];
        }
        else if (puntos == 1 && s.Length - s.IndexOf('.') - 1 is 1 or 2)
            normalizado = s;                                                   // 9875650.50
        else if (puntos >= 1)
        {
            if (!MilesConPunto(s)) return false;                               // 9.875.650
            normalizado = s.Replace(".", string.Empty);
        }
        else
            normalizado = s;

        if (!decimal.TryParse(normalizado, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor))
            return false;
        if (negativo) valor = -valor;
        return true;
    }

    private static bool MilesConPunto(string entero) =>
        System.Text.RegularExpressions.Regex.IsMatch(entero, @"^[0-9]{1,3}(\.[0-9]{3})+$");

    /// <summary>Formato argentino con dos decimales: 1.234.567,89.</summary>
    public static string Formatear(decimal valor) => valor.ToString("#,##0.00", Cultura);

    /// <summary>Redondeo a centavos, igual en todo el módulo (la mitad se redondea hacia afuera).</summary>
    public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
