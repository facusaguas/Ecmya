using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Servicio para generar archivos Excel con los datos de vouchers procesados
/// </summary>
public interface IVoucherExcelService
{
    /// <summary>
    /// Genera un archivo Excel con los datos de los vouchers procesados
    /// </summary>
    /// <param name="results">Lista de resultados del procesamiento</param>
    /// <param name="clientName">Nombre del cliente</param>
    /// <param name="month">Mes del reporte</param>
    /// <param name="year">Año del reporte</param>
    /// <returns>Bytes del archivo Excel generado</returns>
    byte[] GenerateExcel(
        List<VoucherProcessingResultDto> results,
        string clientName,
        int month,
        int year);

    /// <summary>
    /// Genera un archivo Excel desde los datos procesados en la base de datos
    /// </summary>
    /// <param name="reportId">ID del reporte</param>
    /// <returns>Bytes del archivo Excel generado</returns>
    Task<byte[]> GenerateExcelFromReportAsync(int reportId);

    /// <summary>
    /// Genera y guarda un archivo Excel en la ruta especificada
    /// </summary>
    /// <param name="results">Lista de resultados del procesamiento</param>
    /// <param name="clientName">Nombre del cliente</param>
    /// <param name="month">Mes del reporte</param>
    /// <param name="year">Año del reporte</param>
    /// <param name="outputPath">Ruta donde guardar el archivo</param>
    /// <returns>Ruta completa del archivo guardado</returns>
    Task<string> GenerateAndSaveExcelAsync(
        List<VoucherProcessingResultDto> results,
        string clientName,
        int month,
        int year,
        string outputPath);
}
