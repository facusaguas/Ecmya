using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Motor;
using EMCYA.Modulos.Proyecciones.Reglas;

namespace EMCYA.Modulos.Proyecciones.Servicios;

/// <summary>
/// Servicio que orquesta el procesamiento completo de un documento:
/// 1. Extracción de texto del PDF
/// 2. Clasificación del tipo de documento
/// 3. Lectura y extracción de conceptos
/// 4. Proyección hacia las columnas
/// </summary>
public sealed class ProcesadorDocumentos
{
    private readonly ReglasProyeccion _reglas;
    private readonly ClasificadorDocumentos _clasificador;
    private readonly Dictionary<string, ILectorDocumento> _lectores;
    private readonly MotorProyeccion _motor;

    public ProcesadorDocumentos(ReglasProyeccion reglas)
    {
        _reglas = reglas;
        _clasificador = new ClasificadorDocumentos(reglas);
        _motor = new MotorProyeccion(reglas);
        
        // Registrar lectores disponibles
        _lectores = new Dictionary<string, ILectorDocumento>
        {
            ["SALUD_PUBLICA"] = new LectorSaludPublica()
        };
    }

    /// <summary>
    /// Procesa un documento PDF completo: desde los bytes hasta las celdas proyectadas.
    /// </summary>
    public ResultadoProcesamiento Procesar(byte[] pdfBytes, string nombreArchivo)
    {
        var resultado = new ResultadoProcesamiento
        {
            NombreArchivo = nombreArchivo,
            Avisos = []
        };

        try
        {
            // 1. Extraer texto del PDF
            var documento = ExtractorTextoPdf.Extraer(pdfBytes);
            if (!documento.TieneTexto)
            {
                resultado.Avisos.Add("El documento no tiene texto extraíble");
                return resultado;
            }

            // 2. Clasificar el tipo de documento
            var tipoDocumento = _clasificador.Clasificar(nombreArchivo, documento);
            if (tipoDocumento == null)
            {
                resultado.Avisos.Add("No se pudo identificar el tipo de documento");
                return resultado;
            }

            resultado.TipoDocumento = tipoDocumento;

            // 3. Verificar si hay lector disponible para este tipo
            if (!_lectores.TryGetValue(tipoDocumento, out var lector))
            {
                resultado.Avisos.Add($"No hay lector implementado para el tipo '{tipoDocumento}'");
                return resultado;
            }

            // 4. Leer y extraer conceptos del documento
            var lectura = lector.Leer(documento);
            resultado.Avisos.AddRange(lectura.Avisos);

            if (lectura.Periodo == null)
            {
                resultado.Avisos.Add("No se pudo extraer el período del documento");
                return resultado;
            }

            resultado.Periodo = lectura.Periodo;
            resultado.ConceptosExtraidos = lectura.Conceptos.Count;

            // 5. Proyectar los conceptos hacia las columnas
            var proyeccion = _motor.Proyectar(lectura);
            resultado.Avisos.AddRange(proyeccion.Avisos);
            resultado.Celdas = proyeccion.Celdas;

            resultado.Exitoso = true;
        }
        catch (Exception ex)
        {
            resultado.Avisos.Add($"Error al procesar el documento: {ex.Message}");
        }

        return resultado;
    }

    /// <summary>
    /// Registra un lector personalizado para un tipo de documento.
    /// </summary>
    public void RegistrarLector(ILectorDocumento lector)
    {
        _lectores[lector.TipoDocumento] = lector;
    }
}
