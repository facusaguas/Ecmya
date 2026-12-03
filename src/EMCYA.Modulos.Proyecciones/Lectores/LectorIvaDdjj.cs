using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector de DDJJ de IVA F.2051 / IVA Simple.
/// Extrae saldos al cierre del período (saldos técnicos y de libre disponibilidad).
/// </summary>
public sealed class LectorIvaDdjj : ILectorDocumento
{
    public string TipoDocumento => "IVA_DDJJ";

    public ResultadoLectura Leer(DocumentoTexto documento)
    {
        var texto = documento.ComoTexto();
        
        var resultado = new ResultadoLectura
        {
            Tipo = TipoDocumento,
            Periodo = ExtraerPeriodo(texto),
            Conceptos = []
        };

        ExtraerSaldos(texto, resultado.Conceptos);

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

    private static void ExtraerSaldos(string texto, Dictionary<string, decimal> conceptos)
    {
        var lineas = texto.Split('\n');

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            // Buscar "Saldo de Impuesto a Favor de ARCA/AFIP" o "Saldo Técnico a Favor de ARCA/AFIP"
            if (Regex.IsMatch(lineaNormalizada, @"saldo (de impuesto|tecnico) a favor (de )?(arca|afip|la afip)", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var saldo = NumeroAr.DesdeDocumento(importes[^1]);
                    conceptos["IVA_SALDO_TECNICO_ARCA"] = saldo;
                }
            }

            // Buscar "Saldo Técnico a Favor del Contribuyente" (del período, no el anterior)
            if (Regex.IsMatch(lineaNormalizada, @"saldo tecnico a favor del contribuyente", RegexOptions.IgnoreCase) &&
                !Regex.IsMatch(lineaNormalizada, @"del periodo anterior|del período anterior", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var saldo = NumeroAr.DesdeDocumento(importes[^1]);
                    conceptos["IVA_SALDO_TECNICO_CONTRIB"] = saldo;
                }
            }

            // Buscar "Saldo de Libre Disponibilidad a Favor del Contribuyente" o 
            // "Saldo de Impuesto a Favor del Contribuyente" (no del período anterior)
            if (Regex.IsMatch(lineaNormalizada, @"saldo (de impuesto|de libre disponibilidad) a favor del contribuyente", RegexOptions.IgnoreCase) &&
                !Regex.IsMatch(lineaNormalizada, @"del periodo anterior|del período anterior", RegexOptions.IgnoreCase))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var saldo = NumeroAr.DesdeDocumento(importes[^1]);
                    conceptos["IVA_SALDO_LIBRE_DISP"] = saldo;
                }
            }
        }
    }
}
