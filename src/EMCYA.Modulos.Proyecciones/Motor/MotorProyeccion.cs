using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Reglas;

namespace EMCYA.Modulos.Proyecciones.Motor;

/// <summary>
/// Motor que aplica las reglas de negocio para proyectar los conceptos extraídos
/// de los documentos hacia las columnas de la planilla de proyección.
/// </summary>
public sealed class MotorProyeccion
{
    private readonly ReglasProyeccion _reglas;

    public MotorProyeccion(ReglasProyeccion reglas)
    {
        _reglas = reglas;
    }

    /// <summary>
    /// Proyecta los conceptos de un documento hacia las columnas correspondientes.
    /// </summary>
    public ResultadoProyeccion Proyectar(ResultadoLectura lectura)
    {
        var resultado = new ResultadoProyeccion
        {
            Periodo = lectura.Periodo,
            Celdas = new Dictionary<string, decimal>(),
            Avisos = new List<string>(lectura.Avisos)
        };

        if (lectura.Periodo == null)
        {
            resultado.Avisos.Add("El documento no tiene período identificado");
            return resultado;
        }

        // Buscar las columnas asociadas a cada concepto
        foreach (var (codigoConcepto, importe) in lectura.Conceptos)
        {
            var columnas = ObtenerColumnasParaConcepto(codigoConcepto);
            
            if (columnas.Count == 0)
            {
                resultado.Avisos.Add($"El concepto '{codigoConcepto}' no está mapeado a ninguna columna");
                continue;
            }

            foreach (var columna in columnas)
            {
                // Si la columna ya tiene un valor, sumar (para casos donde múltiples conceptos van a la misma columna)
                if (resultado.Celdas.ContainsKey(columna))
                    resultado.Celdas[columna] += importe;
                else
                    resultado.Celdas[columna] = importe;
            }
        }

        return resultado;
    }

    /// <summary>
    /// Obtiene las columnas de destino para un concepto dado.
    /// </summary>
    private List<string> ObtenerColumnasParaConcepto(string codigoConcepto)
    {
        var columnas = new List<string>();

        // Buscar el concepto en las reglas
        var concepto = _reglas.Conceptos.FirstOrDefault(c => c.Codigo == codigoConcepto);
        if (concepto == null)
            return columnas;

        // Buscar las columnas que tienen este concepto en su cuenta
        foreach (var columna in _reglas.Columnas)
        {
            if (CuentaContieneConcepto(columna.Cuenta, concepto.Codigo))
            {
                columnas.Add(columna.Codigo);
            }
        }

        return columnas;
    }

    /// <summary>
    /// Verifica si una expresión de cuenta contiene un concepto específico.
    /// </summary>
    private bool CuentaContieneConcepto(string cuentaExpresion, string codigoConcepto)
    {
        // La cuenta puede ser:
        // 1. El código exacto del concepto
        // 2. Una expresión que contiene el concepto (ej: "SP_TOTAL" o "BANCO_A + BANCO_B")
        
        if (cuentaExpresion == codigoConcepto)
            return true;

        // Verificar si el concepto aparece en la expresión
        // (una implementación simple que busca el código como palabra completa)
        var terminos = cuentaExpresion.Split(new[] { '+', '-', '*', '/', '(', ')', ' ' }, 
            StringSplitOptions.RemoveEmptyEntries);
        
        return terminos.Any(t => t.Trim() == codigoConcepto);
    }
}
