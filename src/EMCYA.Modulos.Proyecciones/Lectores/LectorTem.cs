using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector del Tributo Económico Municipal (TEM) / THYS (Tributo de Higiene y Seguridad).
/// DDJJ mensual de municipalidades.
/// </summary>
public sealed class LectorTem : ILectorDocumento
{
    public string TipoDocumento => "TEM";

    public ResultadoLectura Leer(DocumentoTexto documento)
    {
        var texto = documento.ComoTexto();
        
        var resultado = new ResultadoLectura
        {
            Tipo = TipoDocumento,
            Periodo = ExtraerPeriodo(texto),
            Conceptos = []
        };

        ExtraerConceptos(texto, resultado.Conceptos);

        return resultado;
    }

    private static Periodo? ExtraerPeriodo(string texto)
    {
        var lineas = texto.Split('\n');

        foreach (var linea in lineas)
        {
            var lineaNormalizada = Texto.Normalizar(linea);

            // Patrón 1: "PERIODO: 05/2024" o "PERIODO 05/2024"
            var matchPeriodo = Regex.Match(
                lineaNormalizada, 
                @"periodo\s*:?\s*(\d{1,2})\s*/\s*(\d{4})",
                RegexOptions.IgnoreCase);

            if (matchPeriodo.Success)
            {
                if (int.TryParse(matchPeriodo.Groups[1].Value, out var mes) &&
                    int.TryParse(matchPeriodo.Groups[2].Value, out var anio))
                {
                    if (Periodo.TryParse($"{anio:D4}-{mes:D2}", out var periodo))
                        return periodo;
                }
            }

            // Patrón 2: "MES: 05 AÑO: 2024"
            var matchMesAnio = Regex.Match(
                lineaNormalizada,
                @"mes\s*:?\s*(\d{1,2}).*(?:ano|año)\s*:?\s*(\d{4})",
                RegexOptions.IgnoreCase);

            if (matchMesAnio.Success)
            {
                if (int.TryParse(matchMesAnio.Groups[1].Value, out var mes) &&
                    int.TryParse(matchMesAnio.Groups[2].Value, out var anio))
                {
                    if (Periodo.TryParse($"{anio:D4}-{mes:D2}", out var periodo))
                        return periodo;
                }
            }
        }

        return null;
    }

    private static void ExtraerConceptos(string texto, Dictionary<string, decimal> conceptos)
    {
        var lineas = texto.Split('\n');

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            // Buscar "Total Tributo" (TEM SMT) o "Monto $" del RESUMEN (THYS Yerba Buena)
            if (Regex.IsMatch(lineaNormalizada, @"total tributo|^\s*monto\s*\$", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var total = NumeroAr.DesdeDocumento(importes[0]);
                    conceptos["TEM_TOTAL"] = total;
                }
            }

            // Buscar "Total de Retenciones/Percepciones" o "Total de Retenciones / Percepciones"
            if (Regex.IsMatch(lineaNormalizada, @"total de retenciones\s?/\s?percepciones", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var retPerc = NumeroAr.DesdeDocumento(importes[0]);
                    conceptos["TEM_RET_PERC"] = retPerc;
                }
            }
        }
    }
}
