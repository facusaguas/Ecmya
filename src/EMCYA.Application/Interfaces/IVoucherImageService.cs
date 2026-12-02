using EMCYA.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Servicio para gestión de imágenes de comprobantes
/// </summary>
public interface IVoucherImageService
{
    /// <summary>
    /// Guarda imágenes en disco y crea registros en base de datos
    /// </summary>
    /// <param name="reportId">ID del reporte al que pertenecen las imágenes</param>
    /// <param name="clientId">ID del cliente para organizar carpetas</param>
    /// <param name="year">Año para organizar carpetas</param>
    /// <param name="month">Mes para organizar carpetas</param>
    /// <param name="files">Archivos de imagen subidos</param>
    /// <returns>Estado de éxito y mensaje de error si aplica</returns>
    Task<(bool success, string? error)> SaveImagesAsync(
        int reportId, 
        int clientId, 
        int year, 
        int month, 
        List<IFormFile> files);

    /// <summary>
    /// Elimina todas las imágenes asociadas a un reporte (disco y BD)
    /// </summary>
    /// <param name="reportId">ID del reporte</param>
    /// <returns>Estado de éxito y mensaje de error si aplica</returns>
    Task<(bool success, string? error)> DeleteImagesByReportIdAsync(int reportId);

    /// <summary>
    /// Elimina una imagen específica (disco y BD)
    /// </summary>
    /// <param name="imageId">ID de la imagen</param>
    /// <returns>Estado de éxito y mensaje de error si aplica</returns>
    Task<(bool success, string? error)> DeleteImageAsync(int imageId);

    /// <summary>
    /// Obtiene la ruta física de una imagen
    /// </summary>
    /// <param name="imageId">ID de la imagen</param>
    /// <returns>Ruta física o null si no existe</returns>
    Task<string?> GetImagePhysicalPathAsync(int imageId);

    /// <summary>
    /// Obtiene una imagen por su ID
    /// </summary>
    /// <param name="imageId">ID de la imagen</param>
    /// <returns>DTO de la imagen o null si no existe</returns>
    Task<VoucherImageDto?> GetImageByIdAsync(int imageId);
}
