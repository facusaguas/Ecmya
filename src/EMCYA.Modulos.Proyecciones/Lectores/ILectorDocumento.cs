using EMCYA.Modulos.Proyecciones.Documentos;

namespace EMCYA.Modulos.Proyecciones.Lectores;

/// <summary>
/// Interfaz para lectores de documentos específicos (extractos bancarios, declaraciones juradas, etc.).
/// </summary>
public interface ILectorDocumento
{
    /// <summary>Tipo de documento que este lector puede procesar.</summary>
    string TipoDocumento { get; }

    /// <summary>
    /// Lee un documento de texto y extrae los conceptos relevantes.
    /// </summary>
    ResultadoLectura Leer(DocumentoTexto documento);
}
