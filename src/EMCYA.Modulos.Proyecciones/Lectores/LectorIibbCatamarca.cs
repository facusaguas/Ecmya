using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector de DDJJ de Ingresos Brutos Catamarca F.5563.
/// Contribuyente local de Catamarca de la A.G.R. (reemplaza al CM03 para ese cliente).
/// </summary>
public sealed class LectorIibbCatamarca : ILectorDocumento
{
    public string TipoDocumento => "IIBB_CAT";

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

        // Buscar "Total Liquidación del Impuesto" (antes de deducciones)
        // y "Total Declaración Jurada"
        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            // Buscar "Total Liquidación del Impuesto" o "Total Liquidacion del Impuesto"
            // Tomar la primera ocurrencia (antes de las deducciones)
            if (!conceptos.ContainsKey("IIBB_DETERMINADO") && 
                Regex.IsMatch(lineaNormalizada, @"^total liquidacion del impuesto", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    // Tomar el último importe de la línea
                    var determinado = NumeroAr.DesdeDocumento(importes[^1]);
                    conceptos["IIBB_DETERMINADO"] = determinado;
                }
            }

            // Buscar "Total Declaración Jurada" (puede empezar con "(=)" o similar)
            // Si es negativo, es saldo a favor del contribuyente
            // Si es positivo, es a pagar (y saldo a favor es 0)
            if (Regex.IsMatch(lineaNormalizada, @"total declaracion jurada", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var totalDdjj = NumeroAr.DesdeDocumento(importes[^1]);
                    
                    // Si es negativo (en la DDJJ puede aparecer como negativo o entre paréntesis)
                    if (totalDdjj < 0)
                    {
                        conceptos["IIBB_A_FAVOR"] = Math.Abs(totalDdjj);
                    }
                    else
                    {
                        // Si es positivo, es a pagar y no hay saldo a favor
                        conceptos["IIBB_A_FAVOR"] = 0m;
                    }
                }
                
                break; // Ya encontramos la declaración jurada
            }
        }
    }
}
