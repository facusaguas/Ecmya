using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Servicio para procesar imágenes de vouchers/comprobantes usando Google Gemini AI
/// </summary>
public interface IGeminiVoucherService
{
    /// <summary>
    /// Procesa una imagen de voucher y extrae los datos usando Gemini
    /// </summary>
    /// <param name="imagePath">Ruta física de la imagen</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>DTO con los datos extraídos del voucher</returns>
    Task<GeminiVoucherResponseDto> ProcessImageAsync(string imagePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Procesa múltiples imágenes de vouchers y extrae los datos
    /// </summary>
    /// <param name="imagePaths">Lista de rutas físicas de las imágenes con sus IDs</param>
    /// <param name="onProgress">Callback opcional para reportar progreso</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de resultados de procesamiento</returns>
    Task<List<VoucherProcessingResultDto>> ProcessMultipleImagesAsync(
        List<(int ImageId, string FilePath, string FileName)> imagePaths,
        Action<int, int>? onProgress = null,
        CancellationToken cancellationToken = default);
}
