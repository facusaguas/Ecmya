using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Lector del formulario F.621 de Salud Pública de Tucumán.
/// </summary>
public sealed class LectorSaludPublica : ILectorDocumento
{
    public string TipoDocumento => "SALUD_PUBLICA";

    public ResultadoLectura Leer(DocumentoTexto documento)
    {
        var texto = documento.ComoTexto();
        
        var resultado = new ResultadoLectura
        {
            Tipo = TipoDocumento,
            Periodo = ExtraerPeriodo(texto),
            Conceptos = []
        };

        // Buscar el total de Salud Pública
        var total = ExtraerTotal(texto);
        if (total.HasValue)
        {
            resultado.Conceptos["SP_TOTAL"] = total.Value;
        }

        return resultado;
    }

    /// <summary>
    /// Extrae el período del formulario F.621.
    /// Busca patrones como "PERIODO: 05/2024" o "MES: 05 AÑO: 2024".
    /// </summary>
    private static Periodo? ExtraerPeriodo(string texto)
    {
        var lineas = texto.Split('\n');

        foreach (var linea in lineas)
        {
            var lineaNormalizada = Texto.Normalizar(linea);

            // Patrón 1: "PERIODO: 05/2024" o "PERIODO 05/2024"
            var matchPeriodo = System.Text.RegularExpressions.Regex.Match(
                lineaNormalizada, 
                @"periodo\s*:?\s*(\d{1,2})\s*/\s*(\d{4})",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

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
            var matchMesAnio = System.Text.RegularExpressions.Regex.Match(
                lineaNormalizada,
                @"mes\s*:?\s*(\d{1,2}).*(?:ano|año)\s*:?\s*(\d{4})",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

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
    /// Extrae el total a pagar de Salud Pública.
    /// Busca el último importe después de un renglón que empieza con "x" (marca de verificación).
    /// </summary>
    private static decimal? ExtraerTotal(string texto)
    {
        var lineas = texto.Split('\n');
        decimal? ultimoImporte = null;
        bool encontreX = false;

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            // Buscar línea que empieza con "x" (con espacios opcionales)
            if (System.Text.RegularExpressions.Regex.IsMatch(lineaNormalizada, @"^\s*x\s"))
            {
                encontreX = true;
                
                // Buscar importes en esta línea y las siguientes 3
                for (int j = i; j < Math.Min(i + 4, lineas.Length); j++)
                {
                    var importes = NumeroAr.Importes(lineas[j]);
                    if (importes.Count > 0)
                    {
                        // Tomar el último importe de la línea
                        var importeStr = importes[^1];
                        var importe = NumeroAr.DesdeDocumento(importeStr);
                        if (importe != 0)
                        {
                            ultimoImporte = importe;
                        }
                    }
                }
            }
        }

        return encontreX ? ultimoImporte : null;
    }
}
