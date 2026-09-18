namespace EMCYA.Application.Abstractions;

/// <summary>
/// Servicio para extraer imágenes de archivos PDF
/// </summary>
public interface IPdfImageExtractorService
{
    /// <summary>
    /// Extrae todas las páginas de un PDF como imágenes
    /// </summary>
    /// <param name="pdfPath">Ruta física del archivo PDF</param>
    /// <param name="outputDirectory">Directorio donde guardar las imágenes extraídas</param>
    /// <param name="baseFileName">Nombre base para los archivos de imagen (se agregará _page1, _page2, etc.)</param>
    /// <returns>Lista de rutas de las imágenes extraídas</returns>
    Task<List<string>> ExtractImagesFromPdfAsync(string pdfPath, string outputDirectory, string baseFileName);

    /// <summary>
    /// Convierte una página específica de un PDF a imagen
    /// </summary>
    /// <param name="pdfPath">Ruta física del archivo PDF</param>
    /// <param name="pageNumber">Número de página (1-based)</param>
    /// <param name="outputPath">Ruta completa donde guardar la imagen</param>
    /// <returns>Ruta de la imagen generada</returns>
    Task<string> ConvertPdfPageToImageAsync(string pdfPath, int pageNumber, string outputPath);

    /// <summary>
    /// Obtiene el número total de páginas de un PDF
    /// </summary>
    /// <param name="pdfPath">Ruta física del archivo PDF</param>
    /// <returns>Número total de páginas</returns>
    Task<int> GetPdfPageCountAsync(string pdfPath);
}
