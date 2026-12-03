using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector de Mis Retenciones (PDF, CSV, XLS, XLSX).
/// Extrae retenciones y percepciones, detecta duplicados por CUIT + certificado + importe.
/// Período: mes de la última retención.
/// </summary>
public sealed class LectorRetenciones : ILectorDocumento
{
    public string TipoDocumento => "RETENCIONES";

    public ResultadoLectura Leer(DocumentoTexto documento)
    {
        var texto = documento.ComoTexto();
        
        var resultado = new ResultadoLectura
        {
            Tipo = TipoDocumento,
            Periodo = ExtraerPeriodo(texto),
            Conceptos = []
        };

        ExtraerRetenciones(texto, resultado);

        return resultado;
    }

    private static Periodo? ExtraerPeriodo(string texto)
    {
        // El período se extrae de las fechas de las retenciones
        // Se toma el mes de la última retención
        var lineas = texto.Split('\n');
        Periodo? ultimoPeriodo = null;

        foreach (var linea in lineas)
        {
            // Buscar fechas en formato dd/mm/yyyy, dd-mm-yyyy, o yyyy-mm-dd
            var matchFecha1 = Regex.Match(linea, @"(\d{1,2})[/-](\d{1,2})[/-](\d{4})");
            var matchFecha2 = Regex.Match(linea, @"(\d{4})[/-](\d{1,2})[/-](\d{1,2})");
            
            if (matchFecha1.Success)
            {
                // Formato: dd/mm/yyyy o dd-mm-yyyy
                if (int.TryParse(matchFecha1.Groups[2].Value, out var mes) &&
                    int.TryParse(matchFecha1.Groups[3].Value, out var anio))
                {
                    if (Periodo.TryParse($"{anio:D4}-{mes:D2}", out var periodo))
                    {
                        ultimoPeriodo = periodo;
                    }
                }
            }
            else if (matchFecha2.Success)
            {
                // Formato: yyyy-mm-dd
                if (int.TryParse(matchFecha2.Groups[1].Value, out var anio) &&
                    int.TryParse(matchFecha2.Groups[2].Value, out var mes))
                {
                    if (Periodo.TryParse($"{anio:D4}-{mes:D2}", out var periodo))
                    {
                        ultimoPeriodo = periodo;
                    }
                }
            }
        }

        return ultimoPeriodo;
    }

    private static void ExtraerRetenciones(string texto, ResultadoLectura resultado)
    {
        var lineas = texto.Split('\n');
        var retenciones = new List<Retencion>();
        decimal totalRetenciones = 0;

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            // Detectar líneas que parecen retenciones
            // Formato típico: fecha | CUIT | certificado | descripción | importe
            if (ContieneRetencion(lineaNormalizada))
            {
                var retencion = ParsearRetencion(linea);
                if (retencion != null)
                {
                    // Detectar duplicados por CUIT + certificado + importe
                    if (!EsDuplicado(retenciones, retencion))
                    {
                        retenciones.Add(retencion);
                        totalRetenciones += retencion.Importe;
                    }
                }
            }
        }

        // Guardar total en conceptos
        if (totalRetenciones > 0)
        {
            resultado.Conceptos["RETENCIONES_TOTAL"] = totalRetenciones;
            resultado.Conceptos["RETENCIONES_CANTIDAD"] = retenciones.Count;
        }
    }

    private static bool ContieneRetencion(string linea)
    {
        // Una línea de retención típicamente contiene:
        // - Una fecha
        // - Un CUIT (11 dígitos con o sin guiones)
        // - Un número de certificado
        // - Un importe
        
        var tieneFecha = Regex.IsMatch(linea, @"\d{1,2}[/-]\d{1,2}[/-]\d{4}") || 
                        Regex.IsMatch(linea, @"\d{4}[/-]\d{1,2}[/-]\d{1,2}");
        var tieneCuit = Regex.IsMatch(linea, @"\b\d{2}[-\s]?\d{8}[-\s]?\d{1}\b");
        var tieneImporte = NumeroAr.Importes(linea).Count > 0;
        
        return tieneFecha && tieneCuit && tieneImporte;
    }

    private static Retencion? ParsearRetencion(string linea)
    {
        try
        {
            // Extraer CUIT
            var matchCuit = Regex.Match(linea, @"(\d{2})[-\s]?(\d{8})[-\s]?(\d{1})");
            if (!matchCuit.Success) return null;
            
            var cuit = matchCuit.Groups[1].Value + matchCuit.Groups[2].Value + matchCuit.Groups[3].Value;

            // Extraer certificado (número después del CUIT, típicamente)
            var matchCert = Regex.Match(linea, @"(?:certificado|cert|nro|n°|numero)\s*:?\s*([A-Z0-9\-]+)", RegexOptions.IgnoreCase);
            var certificado = matchCert.Success ? matchCert.Groups[1].Value : string.Empty;

            // Si no hay certificado explícito, buscar números que podrían ser certificados
            if (string.IsNullOrEmpty(certificado))
            {
                var matchNum = Regex.Match(linea, @"\b([A-Z0-9]{5,})\b");
                if (matchNum.Success)
                {
                    certificado = matchNum.Groups[1].Value;
                }
            }

            // Extraer importe (último importe de la línea típicamente)
            var importes = NumeroAr.Importes(linea);
            if (importes.Count == 0) return null;
            
            var importe = NumeroAr.DesdeDocumento(importes[^1]);

            return new Retencion(cuit, certificado, importe);
        }
        catch
        {
            return null;
        }
    }

    private static bool EsDuplicado(List<Retencion> retenciones, Retencion nueva)
    {
        return retenciones.Any(r => 
            r.Cuit == nueva.Cuit && 
            r.Certificado == nueva.Certificado && 
            r.Importe == nueva.Importe);
    }

    private sealed record Retencion(string Cuit, string Certificado, decimal Importe);
}
