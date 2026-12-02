using System.Text.Json.Serialization;

namespace EMCYA.Application.DTOs;

/// <summary>
/// DTO para la respuesta de Gemini al procesar una imagen de voucher/comprobante
/// </summary>
public class GeminiVoucherResponseDto
{
    // ===== IDENTIFICACIÓN DEL COMPROBANTE =====
    
    /// <summary>
    /// Tipo de comprobante (Factura A, Factura B, Factura C, Ticket, Recibo, etc.)
    /// </summary>
    [JsonPropertyName("tipo_comprobante")]
    public string? TipoComprobante { get; set; }

    /// <summary>
    /// Punto de venta (primeros dígitos del número de comprobante)
    /// </summary>
    [JsonPropertyName("punto_venta")]
    public string? PuntoVenta { get; set; }

    /// <summary>
    /// Número de comprobante (sin el punto de venta)
    /// </summary>
    [JsonPropertyName("numero")]
    public string? Numero { get; set; }

    /// <summary>
    /// Punto de registración
    /// </summary>
    [JsonPropertyName("punto_registracion")]
    public string? PuntoRegistracion { get; set; }

    /// <summary>
    /// Fecha del comprobante en formato dd/MM/yyyy
    /// </summary>
    [JsonPropertyName("fecha_emision")]
    public string? FechaEmision { get; set; }

    // ===== DATOS DEL PROVEEDOR/CLIENTE =====

    /// <summary>
    /// Número de documento del proveedor (CUIT/CUIL)
    /// </summary>
    [JsonPropertyName("numero_documento_cliente")]
    public string? NumeroDocumentoCliente { get; set; }

    /// <summary>
    /// Razón social o nombre del proveedor
    /// </summary>
    [JsonPropertyName("razon_social_cliente")]
    public string? RazonSocialCliente { get; set; }

    /// <summary>
    /// Situación de IVA del proveedor (Responsable Inscripto, Monotributista, Exento, etc.)
    /// </summary>
    [JsonPropertyName("situacion_iva_cliente")]
    public string? SituacionIvaCliente { get; set; }

    // ===== CONCEPTOS Y CLASIFICACIÓN =====

    /// <summary>
    /// Código de concepto
    /// </summary>
    [JsonPropertyName("codigo_concepto")]
    public string? CodigoConcepto { get; set; }

    /// <summary>
    /// Tasa de IVA para inscriptos (puede ser vacío si hay múltiples tasas)
    /// </summary>
    [JsonPropertyName("tasa_iva_inscripto")]
    public string? TasaIvaInscripto { get; set; }

    // ===== MONTOS GENERALES =====

    /// <summary>
    /// Importe exento de IVA
    /// </summary>
    [JsonPropertyName("importe_exento")]
    public decimal? ImporteExento { get; set; }

    /// <summary>
    /// Impuestos internos o conceptos no gravados
    /// </summary>
    [JsonPropertyName("impuestos_internos_no_gravado")]
    public decimal? ImpuestosInternosNoGravado { get; set; }

    /// <summary>
    /// Importe neto total (suma de todos los netos gravados)
    /// </summary>
    [JsonPropertyName("importe_neto")]
    public decimal? ImporteNeto { get; set; }

    /// <summary>
    /// IVA total para inscriptos
    /// </summary>
    [JsonPropertyName("iva_inscripto")]
    public decimal? IvaInscripto { get; set; }

    /// <summary>
    /// Importe total del comprobante
    /// </summary>
    [JsonPropertyName("importe_total_comprobante")]
    public decimal? ImporteTotalComprobante { get; set; }

    // ===== OTROS IMPUESTOS Y PERCEPCIONES =====

    /// <summary>
    /// TEM - Tasa Municipal
    /// </summary>
    [JsonPropertyName("tem")]
    public decimal? Tem { get; set; }

    /// <summary>
    /// IBB - Ingresos Brutos
    /// </summary>
    [JsonPropertyName("ibb")]
    public decimal? Ibb { get; set; }

    /// <summary>
    /// Percepción de IVA
    /// </summary>
    [JsonPropertyName("iva_percepcion")]
    public decimal? IvaPercepcion { get; set; }

    /// <summary>
    /// IMP NAC - Impuestos Nacionales
    /// </summary>
    [JsonPropertyName("imp_nac")]
    public decimal? ImpNac { get; set; }

    // ===== IVA DESGLOSADO POR ALÍCUOTA =====

    /// <summary>
    /// Monto de IVA al 21%
    /// </summary>
    [JsonPropertyName("iva_21")]
    public decimal? Iva21 { get; set; }

    /// <summary>
    /// Neto gravado al 21%
    /// </summary>
    [JsonPropertyName("neto_21")]
    public decimal? Neto21 { get; set; }

    /// <summary>
    /// Monto de IVA al 10.5%
    /// </summary>
    [JsonPropertyName("iva_10_5")]
    public decimal? Iva10_5 { get; set; }

    /// <summary>
    /// Neto gravado al 10.5%
    /// </summary>
    [JsonPropertyName("neto_10_5")]
    public decimal? Neto10_5 { get; set; }

    /// <summary>
    /// Monto de IVA al 27%
    /// </summary>
    [JsonPropertyName("iva_27")]
    public decimal? Iva27 { get; set; }

    /// <summary>
    /// Neto gravado al 27%
    /// </summary>
    [JsonPropertyName("neto_27")]
    public decimal? Neto27 { get; set; }

    /// <summary>
    /// Neto sin IVA (0%)
    /// </summary>
    [JsonPropertyName("neto_0")]
    public decimal? Neto0 { get; set; }

    // ===== INFORMACIÓN ADICIONAL =====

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

    // ===== METADATA DEL PROCESAMIENTO =====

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

    /// <summary>
    /// Máximo de requests concurrentes a Gemini API
    /// </summary>
    public int MaxConcurrentRequests { get; set; } = 5;

    /// <summary>
    /// Configuración de optimización de imágenes
    /// </summary>
    public ImageOptimizationConfig ImageOptimization { get; set; } = new();
}

/// <summary>
/// Configuración para la optimización de imágenes antes de enviar a Gemini
/// </summary>
public class ImageOptimizationConfig
{
    /// <summary>
    /// Habilitar optimización de imágenes
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Ancho máximo de la imagen
    /// </summary>
    public int MaxWidth { get; set; } = 1024;

    /// <summary>
    /// Alto máximo de la imagen
    /// </summary>
    public int MaxHeight { get; set; } = 1024;

    /// <summary>
    /// Calidad JPEG (1-100)
    /// </summary>
    public int JpegQuality { get; set; } = 85;
}
