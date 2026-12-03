namespace EMCYA.Modulos.Proyecciones.Dominio;

/// <summary>
/// Vista de solo lectura de la tabla existente <c>clients</c> de EMCYA. El módulo no la modifica ni la incluye en
/// sus migraciones: solo lee razón social (Company), CUIT (Arca) y si está activo.
/// </summary>
public sealed class ClienteEmcya
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Company { get; set; }
    public string? Arca { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Razón social; si no tiene, nombre y apellido.</summary>
    public string RazonSocial => string.IsNullOrWhiteSpace(Company) ? $"{FirstName} {LastName}".Trim() : Company.Trim();
}

/// <summary>Lo que el módulo necesita de cada cliente y <c>clients</c> no tiene (tabla proy_clientes_config).</summary>
public sealed class ClienteConfig
{
    public int ClientId { get; set; }
    public int? MesCierre { get; set; }
    public string? AliasCarpeta { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime? ActualizadoEn { get; set; }
}

public enum EstadoEjercicio { Abierto, Cerrado }

/// <summary>Una proyección por cliente y año de cierre (tabla proy_ejercicios).</summary>
public sealed class Ejercicio
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int AnioCierre { get; set; }
    public int MesCierre { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public EstadoEjercicio Estado { get; set; } = EstadoEjercicio.Abierto;
    public DateTime CreadoEn { get; set; }
    public string? CreadoPor { get; set; }
    public DateTime? CerradoEn { get; set; }
    public string? CerradoPor { get; set; }
}

public enum OrigenCelda { Documento, Manual }

/// <summary>Un importe del renglón de un mes (tabla proy_celdas). Reemplaza la celda y su comentario de la planilla.</summary>
public sealed class Celda
{
    public long Id { get; set; }
    public int EjercicioId { get; set; }
    public DateOnly Periodo { get; set; }
    public string Columna { get; set; } = string.Empty;
    public decimal? Importe { get; set; }
    public OrigenCelda Origen { get; set; } = OrigenCelda.Documento;
    public int? DocumentoId { get; set; }
    /// <summary>Cuenta usada (ej. "SP_TOTAL") y renglones de donde salió cada concepto.</summary>
    public string Cuenta { get; set; } = string.Empty;
    public string? Detalle { get; set; }
    public DateTime ActualizadoEn { get; set; }
    public string? ActualizadoPor { get; set; }
}

public enum EstadoDocumento { Cargado, SinClasificar, FueraDePeriodo, Rechazado, Reemplazado, Borrado, Error }

/// <summary>Archivo subido (tabla proy_documentos). El archivo nunca se borra: los estados lo apartan.</summary>
public sealed class Documento
{
    public int Id { get; set; }
    public int? ClientId { get; set; }
    public int? EjercicioId { get; set; }
    public string? Tipo { get; set; }
    public DateOnly? Periodo { get; set; }
    public string Sha256 { get; set; } = string.Empty;
    public string NombreOriginal { get; set; } = string.Empty;
    public string? NombreEstandar { get; set; }
    public string Ruta { get; set; } = string.Empty;
    public long Bytes { get; set; }
    /// <summary>0 = original, n = rectificativa n.</summary>
    public int? Secuencia { get; set; }
    public EstadoDocumento Estado { get; set; }
    public string? Motivo { get; set; }
    public string? UsuarioEmail { get; set; }
    public DateTime SubidoEn { get; set; }
    public DateTime? ProcesadoEn { get; set; }
    public DateTime? BorradoEn { get; set; }

    public string NombreParaMostrar => NombreEstandar ?? NombreOriginal;
}

/// <summary>Texto ya extraído de un archivo, por hash del contenido y versión del extractor (punto 7).</summary>
public sealed class TextoDocumento
{
    public string Sha256 { get; set; } = string.Empty;
    public string VersionExtractor { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    public int Paginas { get; set; }
    public bool UsaOcr { get; set; }
    public DateTime CreadoEn { get; set; }
}

public enum ResultadoCarga { Ok, ConAvisos, Revisar, Error }

/// <summary>Historial de cargas (reemplaza HISTORIAL_CARGAS.csv e informe_AAAA-MM.txt).</summary>
public sealed class Carga
{
    public long Id { get; set; }
    public int ClientId { get; set; }
    public int? EjercicioId { get; set; }
    public DateOnly? Periodo { get; set; }
    public ResultadoCarga Resultado { get; set; }
    public int CeldasEscritas { get; set; }
    /// <summary>Avisos en JSON (lista de textos).</summary>
    public string Avisos { get; set; } = "[]";
    public string Control { get; set; } = string.Empty;
    public string Informe { get; set; } = string.Empty;
    /// <summary>Ids de los documentos usados, en JSON.</summary>
    public string Documentos { get; set; } = "[]";
    public long? VersionId { get; set; }
    public string? UsuarioEmail { get; set; }
    public DateTime Fecha { get; set; }
}

/// <summary>Copia del estado de un ejercicio antes de modificarlo (punto 8). Se guardan las últimas 10 por cliente.</summary>
public sealed class VersionProyeccion
{
    public long Id { get; set; }
    public int ClientId { get; set; }
    public int? EjercicioId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    /// <summary>Estado del ejercicio en JSON comprimido con gzip.</summary>
    public byte[] Contenido { get; set; } = [];
    public string? UsuarioEmail { get; set; }
    public DateTime CreadoEn { get; set; }
}


/// <summary>Cuenta bancaria de un cliente (tabla proy_cuentas_bancarias).</summary>
public sealed class CuentaBancaria
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string Banco { get; set; } = string.Empty;
    /// <summary>CBU de 22 dígitos.</summary>
    public string Cbu { get; set; } = string.Empty;
    /// <summary>Moneda: ARS o USD.</summary>
    public string Moneda { get; set; } = "ARS";
    /// <summary>Título del bloque en el extracto (ej: "Cuenta Corriente en Pesos").</summary>
    public string? TituloBloque { get; set; }
}

public enum CategoriaMov { Comision, Interes, InteresGanado, Prestamo, Otro }

/// <summary>Resumen del mes de una cuenta bancaria (tabla proy_banco_meses).</summary>
public sealed class BancoMes
{
    public long Id { get; set; }
    public int CuentaId { get; set; }
    public DateOnly Periodo { get; set; }
    public decimal? Debitos25413 { get; set; }
    public decimal? Creditos25413 { get; set; }
    public decimal? Comisiones { get; set; }
    public decimal? Intereses { get; set; }
    public decimal? InteresesGanados { get; set; }
    public decimal? SaldoFinal { get; set; }
    public int? DocumentoId { get; set; }
}

/// <summary>Movimiento bancario individual (tabla proy_banco_movimientos).</summary>
public sealed class BancoMovimiento
{
    public long Id { get; set; }
    public int CuentaId { get; set; }
    public DateOnly Fecha { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public CategoriaMov Categoria { get; set; } = CategoriaMov.Otro;
    /// <summary>Hash de la línea para detectar duplicados.</summary>
    public string Huella { get; set; } = string.Empty;
}
