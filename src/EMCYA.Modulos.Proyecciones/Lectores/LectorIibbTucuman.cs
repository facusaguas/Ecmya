using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector de DDJJ de Ingresos Brutos Tucumán F.611.
/// Contribuyente local de Tucumán (reemplaza al CM03 para ese cliente).
/// </summary>
public sealed class LectorIibbTucuman : ILectorDocumento
{
    public string TipoDocumento => "IIBB_TUC";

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

        // Buscar el renglón de totales con formato:
        // base_imponible_total   impuesto_total
        // Ejemplo: "1.234.567,89  12.345,68"
        // Patrón: línea con dos importes separados por espacios

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea).Trim();

            // Buscar línea que tiene exactamente 2 importes (base imponible e impuesto)
            // y que empieza con un número (no tiene texto antes)
            var match = Regex.Match(lineaNormalizada, @"^([\d.,]+)\s+([\d.,]+)$");
            
            if (match.Success)
            {
                var importes = NumeroAr.Importes(linea);
                
                if (importes.Count == 2)
                {
                    // Segunda columna: Impuesto determinado
                    var determinado = NumeroAr.DesdeDocumento(importes[1]);
                    
                    // Solo tomar si es un valor significativo (mayor a 0)
                    if (determinado > 0)
                    {
                        conceptos["IIBB_DETERMINADO"] = determinado;
                        
                        // Calcular saldo a favor (si es necesario, según lógica del F.611)
                        // Por ahora, extraer de forma especial según el patrón "a_favor_f611"
                        CalcularSaldoAFavor(lineas, i, conceptos);
                        
                        break; // Solo procesar el primer total encontrado
                    }
                }
            }
        }
    }

    private static void CalcularSaldoAFavor(string[] lineas, int indiceTotales, Dictionary<string, decimal> conceptos)
    {
        // El saldo a favor se calcula según la lógica específica del F.611:
        // Se buscan deducciones, retenciones, pagos a cuenta, etc. después del total
        // y se recalcula el saldo a favor del contribuyente
        
        decimal saldoAFavor = 0;
        
        // Buscar líneas posteriores al total con conceptos de saldo a favor
        for (int i = indiceTotales + 1; i < Math.Min(indiceTotales + 20, lineas.Length); i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);
            
            // Buscar patrones de saldo a favor del contribuyente
            // Ignorar "saldo a favor del período anterior" o similares
            if ((lineaNormalizada.Contains("saldo a favor del contribuyente") || 
                 (lineaNormalizada.Contains("a favor del contribuyente") && !lineaNormalizada.Contains("periodo anterior") && !lineaNormalizada.Contains("período anterior"))))
            {
                // Extraer solo la parte después del texto "a favor del contribuyente"
                var match = Regex.Match(lineaNormalizada, @"(?:saldo a favor del contribuyente|a favor del contribuyente)[^0-9]*([0-9.,\s]+)", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    var parteImportes = match.Groups[1].Value;
                    var importes = NumeroAr.Importes(parteImportes);
                    if (importes.Count > 0)
                    {
                        saldoAFavor = NumeroAr.DesdeDocumento(importes[0]);
                        break;
                    }
                }
            }
        }
        
        conceptos["IIBB_A_FAVOR"] = saldoAFavor;
    }
}
