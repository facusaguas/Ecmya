using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Dominio;
using System.Text.RegularExpressions;

namespace EMCYA.Modulos.Proyecciones.Lectores.Bancos;

/// <summary>
/// Lector para extractos del Banco BBVA.
/// Soporta múltiples cuentas por extracto y patrones específicos de comisiones.
/// </summary>
public sealed class LectorBbva : LectorBancoBase
{
    protected override string NombreBanco => "BBVA";

    public override ResultadoBanco Leer(DocumentoTexto documento)
    {
        var textoCompleto = documento.ComoTexto();
        
        var resultado = new ResultadoBanco
        {
            Periodo = ExtraerPeriodo(textoCompleto),
            Cbu = string.Empty,
            Moneda = DetectarMoneda(textoCompleto),
            Banco = NombreBanco
        };

        var lineas = textoCompleto.NormalizarSaltos().Split('\n');

        // Buscar CBU del extracto
        string? cbuEncontrado = null;
        string? tituloBloqueEncontrado = null;

        for (int i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            var lineaNormalizada = Texto.Normalizar(linea);

            // Buscar CBU (formato: 0170XXXXXXXXXXXXXXXXXXXX o con guiones)
            var matchCbu = Regex.Match(linea, @"0170[\d\-\s]{18,25}");
            if (matchCbu.Success)
            {
                var cbu = ValidarCbu(matchCbu.Value);
                if (cbu != null)
                {
                    cbuEncontrado = cbu;
                    
                    // Buscar título del bloque en líneas anteriores
                    for (int j = Math.Max(0, i - 3); j < i; j++)
                    {
                        var lineaAnterior = Texto.Normalizar(lineas[j]);
                        if (lineaAnterior.Contains("cuenta corriente") || 
                            lineaAnterior.Contains("caja de ahorro"))
                        {
                            tituloBloqueEncontrado = lineas[j].Trim();
                            break;
                        }
                    }
                    break;
                }
            }
        }

        if (cbuEncontrado == null)
        {
            resultado.Avisos.Add("No se pudo extraer el CBU del extracto");
            return resultado;
        }

        resultado.Cbu = cbuEncontrado;
        resultado.TituloBloque = tituloBloqueEncontrado;

        // Extraer totales y movimientos
        decimal totalComisiones = 0;
        decimal totalIntereses = 0;
        decimal totalInteresesGanados = 0;
        decimal? debitos = null;
        decimal? creditos = null;
        decimal? saldoFinal = null;

        foreach (var linea in lineas)
        {
            var lineaNormalizada = Texto.Normalizar(linea);

            // Buscar débitos totales
            if (lineaNormalizada.Contains("total debitos") || lineaNormalizada.Contains("debitos del periodo"))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    debitos = NumeroAr.DesdeDocumento(importes[^1]); // Último importe de la línea
                }
            }

            // Buscar créditos totales
            if (lineaNormalizada.Contains("total creditos") || lineaNormalizada.Contains("creditos del periodo"))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    creditos = NumeroAr.DesdeDocumento(importes[^1]);
                }
            }

            // Buscar saldo final
            if (lineaNormalizada.Contains("saldo al") && lineaNormalizada.Contains("/"))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    saldoFinal = NumeroAr.DesdeDocumento(importes[^1]);
                }
            }

            // Buscar comisiones (patrón específico de BBVA)
            if (lineaNormalizada.Contains("comision") || lineaNormalizada.Contains("cargo"))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var importe = NumeroAr.DesdeDocumento(importes[^1]);
                    totalComisiones += Math.Abs(importe);

                    // Intentar extraer fecha
                    var matchFecha = Regex.Match(linea, @"(\d{2})[/\-](\d{2})");
                    DateOnly? fecha = null;
                    if (matchFecha.Success && resultado.Periodo.HasValue)
                    {
                        if (int.TryParse(matchFecha.Groups[1].Value, out int dia) &&
                            int.TryParse(matchFecha.Groups[2].Value, out int mes))
                        {
                            try
                            {
                                fecha = new DateOnly(resultado.Periodo.Value.Anio, mes, dia);
                            }
                            catch
                            {
                                // Fecha inválida, ignorar
                            }
                        }
                    }

                    if (fecha.HasValue)
                    {
                        resultado.Movimientos.Add(new MovimientoBanco
                        {
                            Fecha = fecha.Value,
                            Concepto = linea.Trim(),
                            Importe = Math.Abs(importe),
                            Categoria = CategoriaMov.Comision
                        });
                    }
                }
            }

            // Buscar intereses debitados
            if (lineaNormalizada.Contains("interes") && !lineaNormalizada.Contains("ganado"))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var importe = NumeroAr.DesdeDocumento(importes[^1]);
                    if (importe < 0) // Intereses debitados son negativos
                    {
                        totalIntereses += Math.Abs(importe);
                    }
                }
            }

            // Buscar intereses ganados (acreditados)
            if (lineaNormalizada.Contains("interes") && lineaNormalizada.Contains("ganado"))
            {
                var importes = NumeroAr.Importes(linea);
                if (importes.Count > 0)
                {
                    var importe = NumeroAr.DesdeDocumento(importes[^1]);
                    if (importe > 0) // Intereses ganados son positivos
                    {
                        totalInteresesGanados += importe;
                    }
                }
            }
        }

        resultado.Debitos25413 = debitos;
        resultado.Creditos25413 = creditos;
        resultado.Comisiones = totalComisiones > 0 ? totalComisiones : null;
        resultado.Intereses = totalIntereses > 0 ? totalIntereses : null;
        resultado.InteresesGanados = totalInteresesGanados > 0 ? totalInteresesGanados : null;
        resultado.SaldoFinal = saldoFinal;

        return resultado;
    }
}
