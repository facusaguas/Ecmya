using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector del Libro IVA Digital del Portal IVA (archivo ZIP con XMLs y CSVs).
/// </summary>
public sealed class LectorLibroIva : ILectorDocumento
{
    public string TipoDocumento => "LIBRO_IVA";

    public ResultadoLectura Leer(DocumentoTexto documento)
    {
        var resultado = new ResultadoLectura
        {
            Tipo = TipoDocumento,
            Periodo = null, // Se extraerá del XML si está disponible
            Conceptos = []
        };

        var texto = documento.ComoTexto();
        
        // Detectar tipo de contenido
        if (EsCsv(texto))
        {
            LeerCsv(texto, resultado);
        }
        else if (EsXml(texto))
        {
            LeerXml(texto, resultado);
        }
        // Si es ZIP, en producción se pasaría como bytes y se procesaría aquí
        // Por ahora, los ZIPs deben descomprimirse antes de procesar

        return resultado;
    }

    private static bool EsCsv(string texto)
    {
        return texto.Contains(';') && (texto.Contains("Neto Gravado") || texto.Contains("comprobantes"));
    }

    private static bool EsXml(string texto)
    {
        return texto.TrimStart().StartsWith("<?xml") || texto.TrimStart().StartsWith("<");
    }

    private static void LeerCsv(string texto, ResultadoLectura resultado)
    {
        var lineas = texto.Split('\n');
        if (lineas.Length < 2) return; // Necesita al menos cabecera + 1 fila

        var cabecera = lineas[0].Split(';');
        
        // Detectar si es ventas o compras por las columnas
        var esVentas = texto.Contains("comprobantes_ventas", StringComparison.OrdinalIgnoreCase) ||
                       Array.Exists(cabecera, c => c.Contains("Fecha Emisión"));
        
        var esCompras = texto.Contains("comprobantes_compras", StringComparison.OrdinalIgnoreCase) ||
                        Array.Exists(cabecera, c => c.Contains("Fecha Comprobante"));

        // Buscar índices de columnas relevantes
        var indices = ObtenerIndicesCsv(cabecera);

        // Procesar filas de datos
        for (int i = 1; i < lineas.Length; i++)
        {
            var linea = lineas[i].Trim();
            if (string.IsNullOrWhiteSpace(linea)) continue;

            var columnas = linea.Split(';');
            if (columnas.Length < cabecera.Length) continue;

            if (esVentas)
            {
                AcumularConceptosVentas(columnas, indices, resultado.Conceptos);
            }
            else if (esCompras)
            {
                AcumularConceptosCompras(columnas, indices, resultado.Conceptos);
            }
        }
    }

    private static Dictionary<string, int> ObtenerIndicesCsv(string[] cabecera)
    {
        var indices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        
        for (int i = 0; i < cabecera.Length; i++)
        {
            var col = Texto.Normalizar(cabecera[i]);
            indices[col] = i;
            
            // Mapeos específicos
            if (col.Contains("neto gravado iva 2.5") || col.Contains("neto gravado iva 2,5"))
                indices["NETO_25"] = i;
            if (col.Contains("neto gravado iva 5"))
                indices["NETO_5"] = i;
            if (col.Contains("neto gravado iva 10.5") || col.Contains("neto gravado iva 10,5"))
                indices["NETO_105"] = i;
            if (col.Contains("neto gravado iva 21"))
                indices["NETO_21"] = i;
            if (col.Contains("neto gravado iva 27"))
                indices["NETO_27"] = i;
            if (col.Contains("neto gravado iva 0"))
                indices["NETO_0"] = i;
            if (col.Contains("importe exento"))
                indices["EXENTO"] = i;
            if (col.Contains("importe no gravado"))
                indices["NO_GRAVADO"] = i;
        }
        
        return indices;
    }

    private static void AcumularConceptosVentas(string[] columnas, Dictionary<string, int> indices, Dictionary<string, decimal> conceptos)
    {
        AcumularColumna(columnas, indices, "NETO_25", "VTA_NETO_25", conceptos);
        AcumularColumna(columnas, indices, "NETO_5", "VTA_NETO_5", conceptos);
        AcumularColumna(columnas, indices, "NETO_105", "VTA_NETO_105", conceptos);
        AcumularColumna(columnas, indices, "NETO_21", "VTA_NETO_21", conceptos);
        AcumularColumna(columnas, indices, "NETO_27", "VTA_NETO_27", conceptos);
        AcumularColumna(columnas, indices, "NETO_0", "VTA_NETO_0", conceptos);
        AcumularColumna(columnas, indices, "EXENTO", "VTA_EXENTO", conceptos);
        AcumularColumna(columnas, indices, "NO_GRAVADO", "VTA_NO_GRAV", conceptos);
    }

    private static void AcumularConceptosCompras(string[] columnas, Dictionary<string, int> indices, Dictionary<string, decimal> conceptos)
    {
        AcumularColumna(columnas, indices, "NETO_0", "CPA_NETO_0", conceptos);
        AcumularColumna(columnas, indices, "NETO_21", "CPA_NETO_21", conceptos);
        AcumularColumna(columnas, indices, "NETO_105", "CPA_NETO_105", conceptos);
        AcumularColumna(columnas, indices, "NETO_27", "CPA_NETO_27", conceptos);
    }

    private static void AcumularColumna(string[] columnas, Dictionary<string, int> indices, string nombreIndice, string codigoConcepto, Dictionary<string, decimal> conceptos)
    {
        if (!indices.TryGetValue(nombreIndice, out var idx)) return;
        if (idx >= columnas.Length) return;

        var valor = columnas[idx];
        var importe = ParsearImporteCsv(valor);
        
        if (conceptos.ContainsKey(codigoConcepto))
        {
            conceptos[codigoConcepto] += importe;
        }
        else
        {
            conceptos[codigoConcepto] = importe;
        }
    }

    private static decimal ParsearImporteCsv(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return 0;
        
        // Eliminar espacios y símbolos de moneda
        valor = valor.Trim().Replace("$", "").Replace(" ", "");
        
        // Intentar parsear con formato argentino (punto como miles, coma como decimal)
        if (decimal.TryParse(valor.Replace(".", "").Replace(",", "."), 
                            NumberStyles.Any, 
                            CultureInfo.InvariantCulture, 
                            out var resultado))
        {
            return resultado;
        }
        
        return 0;
    }

    private static void LeerXml(string texto, ResultadoLectura resultado)
    {
        try
        {
            var doc = XDocument.Parse(texto);
            var root = doc.Root;
            if (root == null) return;

            // Buscar nodo de compras
            var compras = root.Descendants()
                             .FirstOrDefault(e => e.Name.LocalName.Equals("iva_compras", StringComparison.OrdinalIgnoreCase));
            
            if (compras != null)
            {
                var info = compras.Descendants()
                                 .FirstOrDefault(e => e.Name.LocalName.Equals("informacion_consolidada", StringComparison.OrdinalIgnoreCase));
                
                if (info != null)
                {
                    // CPA_EXENTAS
                    var exento = info.Descendants()
                                   .FirstOrDefault(e => e.Name.LocalName.Equals("total_exento_no_gravado", StringComparison.OrdinalIgnoreCase));
                    if (exento != null && decimal.TryParse(exento.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var valorExento))
                    {
                        resultado.Conceptos["CPA_EXENTAS"] = valorExento;
                    }

                    // CPA_EXENTAS_NC
                    var exentoNc = info.Descendants()
                                      .FirstOrDefault(e => e.Name.LocalName.Equals("total_exento_no_gravado_nc", StringComparison.OrdinalIgnoreCase));
                    if (exentoNc != null && decimal.TryParse(exentoNc.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var valorExentoNc))
                    {
                        resultado.Conceptos["CPA_EXENTAS_NC"] = valorExentoNc;
                    }

                    // CPA_NO_CF
                    var noCf = info.Descendants()
                                  .FirstOrDefault(e => e.Name.LocalName.Equals("total_compras_no_fiscal", StringComparison.OrdinalIgnoreCase));
                    if (noCf != null && decimal.TryParse(noCf.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var valorNoCf))
                    {
                        resultado.Conceptos["CPA_NO_CF"] = valorNoCf;
                    }

                    // CPA_DTO814
                    var ajustesArt91 = info.Descendants()
                                          .FirstOrDefault(e => e.Name.LocalName.Equals("totales_ajustes_segsoc_art91_ley27467", StringComparison.OrdinalIgnoreCase));
                    if (ajustesArt91 != null)
                    {
                        var computable = ajustesArt91.Descendants()
                                                    .FirstOrDefault(e => e.Name.LocalName.Equals("total_computable", StringComparison.OrdinalIgnoreCase));
                        if (computable != null && decimal.TryParse(computable.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var valorComputable))
                        {
                            resultado.Conceptos["CPA_DTO814"] = valorComputable;
                        }
                    }

                    // CPA_DTO814_2001
                    var ajustesDto814 = info.Descendants()
                                           .FirstOrDefault(e => e.Name.LocalName.Equals("totales_ajustes_segsoc_dto814_2001", StringComparison.OrdinalIgnoreCase));
                    if (ajustesDto814 != null)
                    {
                        var computable = ajustesDto814.Descendants()
                                                     .FirstOrDefault(e => e.Name.LocalName.Equals("total_computable", StringComparison.OrdinalIgnoreCase));
                        if (computable != null && decimal.TryParse(computable.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var valorComputable))
                        {
                            resultado.Conceptos["CPA_DTO814_2001"] = valorComputable;
                        }
                    }
                }
            }
        }
        catch
        {
            // XML inválido o estructura inesperada
        }
    }
}
