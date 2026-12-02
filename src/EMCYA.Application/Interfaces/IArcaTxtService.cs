namespace EMCYA.Application.Interfaces;

/// <summary>
/// Servicio para generar archivos TXT en formato ARCA
/// </summary>
public interface IArcaTxtService
{
    /// <summary>
    /// Genera los archivos TXT para ARCA desde los datos procesados de un reporte usando Gemini AI
    /// </summary>
    /// <param name="reportId">ID del reporte</param>
    /// <returns>Tupla con (compras, alicuotas)</returns>
    Task<(string comprasTxt, string alicuotasTxt)> GenerateArcaTxtFilesAsync(int reportId);

    /// <summary>
    /// Genera los archivos TXT para ARCA desde un archivo Excel usando Gemini AI
    /// </summary>
    /// <param name="excelStream">Stream del archivo Excel</param>
    /// <param name="reportId">ID del reporte</param>
    /// <param name="generateCompras">Si debe generar archivo de compras</param>
    /// <param name="generateAlicuotas">Si debe generar archivo de alícuotas</param>
    /// <returns>Tupla con (compras, alicuotas) - null si no se generó</returns>
    Task<(string? comprasTxt, string? alicuotasTxt)> GenerateArcaTxtFromExcelAsync(
        Stream excelStream, 
        int reportId,
        bool generateCompras = true,
        bool generateAlicuotas = true);

    /// <summary>
    /// Genera los archivos TXT para ARCA desde un archivo Excel usando MAPEO DIRECTO (sin IA)
    /// Más rápido pero requiere que el Excel tenga el formato exacto esperado
    /// </summary>
    /// <param name="excelStream">Stream del archivo Excel</param>
    /// <param name="reportId">ID del reporte</param>
    /// <param name="generateCompras">Si debe generar archivo de compras</param>
    /// <param name="generateAlicuotas">Si debe generar archivo de alícuotas</param>
    /// <returns>Tupla con (compras, alicuotas) - null si no se generó</returns>
    Task<(string? comprasTxt, string? alicuotasTxt)> GenerateArcaTxtFromExcelDirectAsync(
        Stream excelStream, 
        int reportId,
        bool generateCompras = true,
        bool generateAlicuotas = true);
}
