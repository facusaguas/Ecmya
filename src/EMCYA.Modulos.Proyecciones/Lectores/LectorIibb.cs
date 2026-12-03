using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector de DDJJ de Ingresos Brutos - Convenio Multilateral CM03.
/// </summary>
public sealed class LectorIibb : ILectorDocumento
{
    public string TipoDocumento => "IIBB";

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

            // Patrón 2: "MES: 05 AÑO: 2024" o "MES 05 ANO 2024"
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

        // Buscar la fila de TOTALES
        // Formato esperado después de "TOTALES": varios importes separados por espacios
        // Las primeras 4 columnas son: determinado, deducido, retenciones, a_favor
        // Opcional columna 6: a_pagar

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            if (Regex.IsMatch(lineaNormalizada, @"^totales\b", RegexOptions.IgnoreCase))
            {
                // Extraer la parte después de "TOTALES"
                var match = Regex.Match(lineaNormalizada, @"^totales\s+(.+)$", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var parteImportes = match.Groups[1].Value;
                    var importes = NumeroAr.Importes(parteImportes);
                    
                    if (importes.Count >= 1)
                    {
                        // Columna 1: Impuesto determinado
                        var determinado = NumeroAr.DesdeDocumento(importes[0]);
                        conceptos["IIBB_DETERMINADO"] = determinado;
                    }

                    if (importes.Count >= 4)
                    {
                        // Columna 4: A favor del contribuyente
                        var aFavor = NumeroAr.DesdeDocumento(importes[3]);
                        conceptos["IIBB_A_FAVOR"] = aFavor;
                    }

                    if (importes.Count >= 6)
                    {
                        // Columna 6: A pagar
                        var aPagar = NumeroAr.DesdeDocumento(importes[5]);
                        conceptos["IIBB_A_PAGAR"] = aPagar;
                    }
                }

                break; // Solo procesar el primer TOTALES encontrado
            }
        }
    }
}
