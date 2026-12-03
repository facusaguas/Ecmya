using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector del formulario F.931 - Declaración en línea SUSS (Seguridad Social).
/// </summary>
public sealed class LectorF931 : ILectorDocumento
{
    public string TipoDocumento => "F931";

    public ResultadoLectura Leer(DocumentoTexto documento)
    {
        var texto = documento.ComoTexto();
        
        var resultado = new ResultadoLectura
        {
            Tipo = TipoDocumento,
            Periodo = ExtraerPeriodo(texto),
            Conceptos = []
        };

        // Extraer todos los conceptos configurados
        ExtraerConceptos(texto, resultado.Conceptos);

        return resultado;
    }

    /// <summary>
    /// Extrae el período del formulario F.931.
    /// Busca patrones como "PERIODO: 05/2024" o "MES: 05 AÑO: 2024".
    /// </summary>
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

    /// <summary>
    /// Extrae todos los conceptos del F.931 según los patrones configurados.
    /// </summary>
    private static void ExtraerConceptos(string texto, Dictionary<string, decimal> conceptos)
    {
        // F931_REM1: "Suma de Rem. 1:"
        ExtraerConcepto(texto, conceptos, "F931_REM1", @"suma de rem\.\s*1\s*:");

        // F931_REM9: "Suma de Rem. 9:"
        ExtraerConcepto(texto, conceptos, "F931_REM9", @"suma de rem\.\s*9\s*:");

        // F931_REM10: "Suma de Rem. 10:"
        ExtraerConcepto(texto, conceptos, "F931_REM10", @"suma de rem\.\s*10\s*:");

        // F931_301: "Total de aportes S.S." o "301 -"
        ExtraerConceptoMultipatron(texto, conceptos, "F931_301", 
            [@"total de aportes s\.s\.", @"\b301\s*-"]);

        // F931_302: "Total de aportes O.S." o "302 -"
        ExtraerConceptoMultipatron(texto, conceptos, "F931_302",
            [@"total de aportes o\.s\.", @"\b302\s*-"]);

        // F931_935: "935 -"
        ExtraerConcepto(texto, conceptos, "F931_935", @"\b935\s*-");

        // F931_351: "Subtotal contribuciones S.S." o "351 -"
        ExtraerConceptoMultipatron(texto, conceptos, "F931_351",
            [@"subtotal contribuciones s\.s\.", @"\b351\s*-"]);

        // F931_352: "Subtotal contribuciones O.S." o "352 -"
        ExtraerConceptoMultipatron(texto, conceptos, "F931_352",
            [@"subtotal contribuciones o\.s\.", @"\b352\s*-"]);

        // F931_360: "360 -"
        ExtraerConcepto(texto, conceptos, "F931_360", @"\b360\s*-");

        // F931_312: "312 -" (L.R.T./ART)
        ExtraerConcepto(texto, conceptos, "F931_312", @"\b312\s*-");

        // F931_028: "028 -" (Seguro Colectivo de Vida)
        ExtraerConcepto(texto, conceptos, "F931_028", @"\b028\s*-");

        // F931_NO_REM: "Conceptos no remunerativos"
        ExtraerConcepto(texto, conceptos, "F931_NO_REM", @"conceptos no remun");
    }

    /// <summary>
    /// Extrae un concepto usando un único patrón regex.
    /// Busca el patrón y toma el primer importe que encuentre en la línea.
    /// </summary>
    private static void ExtraerConcepto(string texto, Dictionary<string, decimal> conceptos, string codigoConcepto, string patron)
    {
        var lineas = texto.Split('\n');

        foreach (var linea in lineas)
        {
            var lineaNormalizada = Texto.Normalizar(linea);

            if (Regex.IsMatch(lineaNormalizada, patron, RegexOptions.IgnoreCase))
            {
                // Buscar importes en esta línea
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    // Tomar el primer importe
                    var importeStr = importes[0];
                    var importe = NumeroAr.DesdeDocumento(importeStr);
                    conceptos[codigoConcepto] = importe;
                    return; // Tomar solo el primero
                }
            }
        }
    }

    /// <summary>
    /// Extrae un concepto que puede tener múltiples patrones alternativos.
    /// Busca cualquiera de los patrones y toma el primer importe.
    /// </summary>
    private static void ExtraerConceptoMultipatron(string texto, Dictionary<string, decimal> conceptos, string codigoConcepto, string[] patrones)
    {
        foreach (var patron in patrones)
        {
            ExtraerConcepto(texto, conceptos, codigoConcepto, patron);
            if (conceptos.ContainsKey(codigoConcepto))
            {
                return; // Ya encontramos el concepto con algún patrón
            }
        }
    }
}
