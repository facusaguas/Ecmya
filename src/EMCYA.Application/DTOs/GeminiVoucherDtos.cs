using System.Text.Json.Serialization;

namespace EMCYA.Application.DTOs;

/// <summary>
/// DTO para la respuesta de Gemini al procesar una imagen de voucher/comprobante
/// </summary>
public class GeminiVoucherResponseDto
{
    /// <summary>
    /// Tipo de comprobante (Factura A, Factura B, Factura C, Ticket, Recibo, etc.)
    /// </summary>
    [JsonPropertyName("tipo_comprobante")]
    public string? TipoComprobante { get; set; }

    /// <summary>
    /// Número de comprobante
    /// </summary>
    [JsonPropertyName("numero_comprobante")]
    public string? NumeroComprobante { get; set; }

    /// <summary>
    /// Fecha del comprobante en formato dd/MM/yyyy
    /// </summary>
    [JsonPropertyName("fecha")]
    public string? Fecha { get; set; }

    /// <summary>
    /// Nombre o razón social del proveedor/vendedor
    /// </summary>
    [JsonPropertyName("proveedor")]
    public string? Proveedor { get; set; }

    /// <summary>
    /// CUIT del proveedor
    /// </summary>
    [JsonPropertyName("cuit_proveedor")]
    public string? CuitProveedor { get; set; }

    /// <summary>
    /// Dirección del proveedor
    /// </summary>
    [JsonPropertyName("direccion_proveedor")]
    public string? DireccionProveedor { get; set; }

    /// <summary>
    /// Condición de IVA del proveedor
    /// </summary>
    [JsonPropertyName("condicion_iva_proveedor")]
    public string? CondicionIvaProveedor { get; set; }

    /// <summary>
    /// Subtotal sin IVA (neto gravado)
    /// </summary>
    [JsonPropertyName("subtotal")]
    public decimal? Subtotal { get; set; }

    /// <summary>
    /// Monto de IVA
    /// </summary>
    [JsonPropertyName("iva")]
    public decimal? Iva { get; set; }

    /// <summary>
    /// Porcentaje de IVA aplicado (10.5, 21, 27, etc.)
    /// </summary>
    [JsonPropertyName("porcentaje_iva")]
    public decimal? PorcentajeIva { get; set; }

    /// <summary>
    /// Otros impuestos o percepciones
    /// </summary>
    [JsonPropertyName("otros_impuestos")]
    public decimal? OtrosImpuestos { get; set; }

    /// <summary>
    /// Total del comprobante
    /// </summary>
    [JsonPropertyName("total")]
    public decimal? Total { get; set; }

    /// <summary>
    /// Descripción o concepto principal del comprobante
    /// </summary>
    [JsonPropertyName("descripcion")]
    public string? Descripcion { get; set; }

    /// <summary>
    /// Forma de pago (Efectivo, Tarjeta, Transferencia, etc.)
    /// </summary>
    [JsonPropertyName("forma_pago")]
    public string? FormaPago { get; set; }

    /// <summary>
    /// Código de autorización electrónica (CAE)
    /// </summary>
    [JsonPropertyName("cae")]
    public string? Cae { get; set; }

    /// <summary>
    /// Fecha de vencimiento del CAE
    /// </summary>
    [JsonPropertyName("vencimiento_cae")]
    public string? VencimientoCae { get; set; }

    /// <summary>
    /// Indica si Gemini pudo procesar correctamente la imagen
    /// </summary>
    [JsonPropertyName("procesado_correctamente")]
    public bool ProcesadoCorrectamente { get; set; }

    /// <summary>
    /// Mensaje de error o advertencia si hubo problemas
    /// </summary>
    [JsonPropertyName("mensaje_error")]
    public string? MensajeError { get; set; }

    /// <summary>
    /// Nivel de confianza de la extracción (0-100)
    /// </summary>
    [JsonPropertyName("confianza")]
    public decimal? Confianza { get; set; }
}

/// <summary>
/// DTO que combina la imagen con su resultado de procesamiento
/// </summary>
public class VoucherProcessingResultDto
{
    /// <summary>
    /// ID de la imagen en la base de datos
    /// </summary>
    public int ImageId { get; set; }

    /// <summary>
    /// Nombre del archivo original
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// Datos extraídos por Gemini
    /// </summary>
    public GeminiVoucherResponseDto? ExtractedData { get; set; }

    /// <summary>
    /// Indica si el procesamiento fue exitoso
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error si el procesamiento falló
    /// </summary>
    public string? Error { get; set; }
}

/// <summary>
/// DTO para el resultado completo del procesamiento de un reporte
/// </summary>
public class VoucherReportProcessingResultDto
{
    /// <summary>
    /// ID del reporte procesado
    /// </summary>
    public int ReportId { get; set; }

    /// <summary>
    /// Total de imágenes en el reporte
    /// </summary>
    public int TotalImages { get; set; }

    /// <summary>
    /// Cantidad de imágenes procesadas exitosamente
    /// </summary>
    public int SuccessfullyProcessed { get; set; }

    /// <summary>
    /// Cantidad de imágenes con errores
    /// </summary>
    public int FailedToProcess { get; set; }

    /// <summary>
    /// Suma total de todos los comprobantes
    /// </summary>
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Ruta del archivo Excel generado
    /// </summary>
    public string? ExcelFilePath { get; set; }

    /// <summary>
    /// Resultados individuales por imagen
    /// </summary>
    public List<VoucherProcessingResultDto> Results { get; set; } = new();

    /// <summary>
    /// Indica si todo el procesamiento fue exitoso
    /// </summary>
    public bool OverallSuccess => FailedToProcess == 0;
}

/// <summary>
/// Configuración para el servicio de Gemini
/// </summary>
public class GeminiConfiguration
{
    public const string SectionName = "Gemini";

    /// <summary>
    /// API Key de Google Gemini
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Modelo a usar (gemini-1.5-flash, gemini-1.5-pro, etc.)
    /// </summary>
    public string Model { get; set; } = "gemini-1.5-flash";

    /// <summary>
    /// Timeout en segundos para las requests
    /// </summary>
    public int TimeoutSeconds { get; set; } = 60;

    /// <summary>
    /// Máximo de reintentos por imagen
    /// </summary>
    public int MaxRetries { get; set; } = 2;
}
