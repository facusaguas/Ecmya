using System.Globalization;
using System.Text;

namespace EMCYA.Modulos.Proyecciones.Comun;

/// <summary>Comparación de textos sin depender de tildes ni mayúsculas (igual que lectores.normalizar del Python).</summary>
public static class Texto
{
    /// <summary>Minúsculas y sin tildes.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;
        var descompuesto = texto.Normalize(NormalizationForm.FormKD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var ch in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        return sb.ToString().ToLowerInvariant();
    }

    /// <summary>
    /// Normaliza un patrón de expresión regular sin romper los escapes: <c>\D</c> sigue siendo <c>\D</c>
    /// (el Python pasaba todo el patrón a minúsculas; ningún patrón actual tiene escapes en mayúscula).
    /// </summary>
    public static string NormalizarPatron(string patron)
    {
        if (string.IsNullOrEmpty(patron)) return string.Empty;
        var sb = new StringBuilder(patron.Length);
        for (var i = 0; i < patron.Length; i++)
        {
            var ch = patron[i];
            if (ch == '\\' && i + 1 < patron.Length)
            {
                sb.Append(ch).Append(patron[i + 1]);
                i++;
                continue;
            }
            sb.Append(Normalizar(ch.ToString()));
        }
        return sb.ToString();
    }

    public static string SoloDigitos(string? texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;
        var sb = new StringBuilder(texto.Length);
        foreach (var ch in texto)
            if (ch is >= '0' and <= '9') sb.Append(ch);
        return sb.ToString();
    }

    /// <summary>
    /// Normaliza saltos de línea: convierte \r\n y \r a \n únicamente.
    /// </summary>
    public static string NormalizarSaltos(this string texto)
    {
        if (string.IsNullOrEmpty(texto)) return string.Empty;
        return texto.Replace("\r\n", "\n").Replace("\r", "\n");
    }
}
