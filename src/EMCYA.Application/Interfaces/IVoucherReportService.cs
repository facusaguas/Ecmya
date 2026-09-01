using EMCYA.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Servicio para gestión de reportes de comprobantes con IA
/// </summary>
public interface IVoucherReportService
{
    /// <summary>
    /// Obtiene reportes de un cliente con filtros opcionales
    /// </summary>
    Task<List<VoucherReportListDto>> GetReportsByClientAsync(
        int clientId, 
        int? month, 
        int? year, 
        string? status);

    /// <summary>
    /// Obtiene el detalle completo de un reporte con sus imágenes
    /// </summary>
    Task<VoucherReportDetailDto?> GetReportByIdAsync(int id);

    /// <summary>
    /// Obtiene una imagen específica por su ID
    /// </summary>
    Task<VoucherImageDto?> GetImageByIdAsync(int imageId);

    /// <summary>
    /// Verifica si existe un reporte duplicado
    /// </summary>
    Task<bool> CheckDuplicateAsync(
        int clientId, 
        int month, 
        int year, 
        int? excludeReportId = null);

    /// <summary>
    /// Crea un nuevo reporte con imágenes
    /// </summary>
    Task<(bool success, string? error, int? reportId)> CreateAsync(
        VoucherReportFormDto dto, 
        List<IFormFile>? files = null);

    /// <summary>
    /// Actualiza un reporte existente
    /// </summary>
    Task<(bool success, string? error)> UpdateAsync(
        VoucherReportFormDto dto, 
        List<IFormFile>? files = null);

    /// <summary>
    /// Elimina un reporte y todas sus imágenes
    /// </summary>
    Task<(bool success, string? error)> DeleteAsync(int id);

    /// <summary>
    /// Actualiza el estado de un reporte
    /// </summary>
    Task<bool> UpdateStatusAsync(int reportId, string newStatus, string? excelPath = null);

    /// <summary>
    /// Actualiza el registro de que el webhook n8n fue disparado
    /// </summary>
    Task<bool> UpdateWebhookTriggeredAsync(int reportId, string? responseData = null);

    /// <summary>
    /// Guarda los datos extraídos por IA para cada imagen
    /// </summary>
    Task<bool> SaveAiExtractedDataAsync(int reportId, List<AiExtractedDataDto> data);

    /// <summary>
    /// Descarga el Excel generado por n8n y lo guarda en el servidor
    /// </summary>
    Task<string?> DownloadAndSaveExcelAsync(int reportId, string excelUrl);

    /// <summary>
    /// Obtiene la ruta física del Excel generado
    /// </summary>
    Task<string?> GetExcelPhysicalPathAsync(int reportId);
}
