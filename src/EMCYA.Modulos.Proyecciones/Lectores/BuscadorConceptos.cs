using System.Globalization;
using System.Text.RegularExpressions;
using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>Importe encontrado en un documento y el renglón de donde salió (para el comentario de la celda).</summary>
public sealed record Hallazgo(decimal? Importe, string Origen)
{
    public bool Encontrado => Importe.HasValue;
    public static Hallazgo NoEncontrado(string motivo = "no se encontró el renglón (o no tenía importe)") => new(null, motivo);
}

/// <summary>
/// Busca el importe de un concepto en el texto del documento. Replica lectores.buscar_concepto / _en_texto del
/// Python para las formas de tomar el importe que leen renglones: primero, ultimo, sumar, n:K y "patrón 1 || patrón 2".
/// Las formas propias de cada documento (csv, xml, movimientos, a_favor_f611…) se agregan con su lector.
/// </summary>
public static class BuscadorConceptos
{
    public static Hallazgo Buscar(DocumentoTexto doc, string patron, string toma, Periodo? periodo = null)
    {
        toma = (toma ?? string.Empty).Trim().ToLowerInvariant();
        if (periodo is { } p)
            patron = patron.Replace("{mes_nombre}", p.NombreMes)
                           .Replace("{anio}", p.Anio.ToString(CultureInfo.InvariantCulture))
                           .Replace("{mm}", p.Mes.ToString("D2", CultureInfo.InvariantCulture));
        return toma switch
        {
            "primero" or "ultimo" or "sumar" => EnTexto(doc.Lineas, patron, toma),
            _ when toma.StartsWith("n:", StringComparison.Ordinal) => EnTexto(doc.Lineas, patron, toma),
            _ => throw new NotSupportedException($"La forma de tomar el importe '{toma}' todavía no está implementada en el módulo."),
        };
    }

    private static Hallazgo EnTexto(IReadOnlyList<string> lineas, string patron, string toma)
    {
        if (patron.Contains("||", StringComparison.Ordinal))
        {
            // "patrón 1 || patrón 2": se usa el primero que aparezca en el documento
            var res = Hallazgo.NoEncontrado();
            foreach (var alt in patron.Split("||").Select(x => x.Trim()).Where(x => x.Length > 0))
            {
                res = EnTexto(lineas, alt, toma);
                if (res.Encontrado) return res;
            }
            return res;
        }

        var rx = new Regex(Texto.NormalizarPatron(patron), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        int? posicion = toma.StartsWith("n:", StringComparison.Ordinal)
            ? int.Parse(toma[2..], CultureInfo.InvariantCulture)
            : null;
        var encontrados = new List<(decimal valor, string origen)>();
        for (var i = 0; i < lineas.Count; i++)
        {
            var l = Texto.Normalizar(lineas[i]);
            var m = rx.Match(l);
            if (!m.Success) continue;
            var nums = NumeroAr.Importes(l[(m.Index + m.Length)..]);
            var origen = lineas[i].Trim();
            if (nums.Count == 0 && i + 1 < lineas.Count)
            {
                nums = NumeroAr.Importes(lineas[i + 1]);                 // el importe quedó en la línea de abajo
                origen += " ⏎ " + lineas[i + 1].Trim();
            }
            if (nums.Count == 0) continue;
            string elegido;
            if (posicion is { } k)
            {
                if (nums.Count < k) continue;
                elegido = nums[k - 1];
            }
            else
                elegido = toma == "primero" ? nums[0] : nums[^1];
            encontrados.Add((NumeroAr.DesdeDocumento(elegido), origen));
            if (toma != "sumar") break;
        }

        if (encontrados.Count == 0) return Hallazgo.NoEncontrado();
        if (toma == "sumar")
            return new Hallazgo(NumeroAr.Redondear(encontrados.Sum(e => e.valor)), string.Join(" + ", encontrados.Select(e => e.origen)));
        return new Hallazgo(encontrados[0].valor, encontrados[0].origen);
    }
}
