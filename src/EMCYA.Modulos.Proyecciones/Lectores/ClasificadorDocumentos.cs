using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Reglas;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Clasifica un documento identificando su tipo según las reglas de documentos
/// (prefijos en el nombre del archivo y patrones en el texto).
/// </summary>
public sealed class ClasificadorDocumentos
{
    private readonly ReglasProyeccion _reglas;

    public ClasificadorDocumentos(ReglasProyeccion reglas)
    {
        _reglas = reglas;
    }

    /// <summary>
    /// Intenta clasificar un documento por su nombre y texto.
    /// </summary>
    /// <param name="nombreArchivo">Nombre del archivo (usado para buscar prefijos)</param>
    /// <param name="documento">Texto del documento (usado para buscar patrones)</param>
    /// <returns>El tipo de documento identificado, o null si no se pudo clasificar</returns>
    public string? Clasificar(string nombreArchivo, DocumentoTexto documento)
    {
        var nombreNormalizado = Texto.Normalizar(nombreArchivo);
        var textoCompleto = Texto.Normalizar(documento.ComoTexto());

        // Buscar por prefijo primero (es más rápido y específico)
        foreach (var doc in _reglas.Documentos)
        {
            if (doc.Prefijos.Any(p => nombreNormalizado.Contains(Texto.Normalizar(p))))
            {
                // Si no tiene grupos de patrones, el prefijo es suficiente
                if (doc.Grupos.Count == 0)
                    return doc.Tipo;
                    
                // Verificar que también cumple con los grupos de patrones
                if (CumplePatrones(textoCompleto, doc.Grupos))
                    return doc.Tipo;
            }
        }

        // Si no se encontró por prefijo, buscar solo por patrones de texto
        foreach (var doc in _reglas.Documentos)
        {
            if (CumplePatrones(textoCompleto, doc.Grupos))
                return doc.Tipo;
        }

        return null;
    }

    /// <summary>
    /// Verifica si el texto cumple con los grupos de patrones del documento.
    /// Un documento cumple si cada grupo tiene al menos uno de sus patrones en el texto.
    /// </summary>
    private static bool CumplePatrones(string textoNormalizado, IReadOnlyList<IReadOnlyList<string>> grupos)
    {
        if (grupos.Count == 0)
            return false;

        foreach (var grupo in grupos)
        {
            // Cada grupo debe tener al menos uno de sus patrones
            var algunPatronDelGrupo = false;
            foreach (var patron in grupo)
            {
                var patronNormalizado = Texto.NormalizarPatron(patron);
                if (textoNormalizado.Contains(patronNormalizado))
                {
                    algunPatronDelGrupo = true;
                    break;
                }
            }

            if (!algunPatronDelGrupo)
                return false; // Este grupo no cumplió
        }

        return true; // Todos los grupos cumplieron
    }
}
