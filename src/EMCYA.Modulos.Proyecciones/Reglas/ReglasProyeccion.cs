using System.Text.Json;
using System.Text.Json.Serialization;

namespace EMCYA.Modulos.Proyecciones.Reglas;

/// <summary>Cómo se reconoce un tipo de documento (hoja DOCUMENTOS de configuracion.xlsx).</summary>
public sealed record ReglaDocumento(
    string Tipo,
    IReadOnlyList<string> Prefijos,
    IReadOnlyList<IReadOnlyList<string>> Grupos,
    string Descripcion,
    bool Obligatorio);

/// <summary>Qué renglón se busca en un documento y qué importe se toma (hoja CONCEPTOS).</summary>
public sealed record ReglaConcepto(
    string Documento,
    string Codigo,
    string Descripcion,
    string Patron,
    string Toma,
    bool Obligatorio,
    string Estado);

/// <summary>Con qué cuenta se arma una columna de la proyección (hoja COLUMNAS).</summary>
public sealed record ReglaColumna(
    string Codigo,
    string Destino,
    string Titulo,
    string Cuenta,
    string Ajuste,
    bool SoloCierre,
    string Nota,
    string Estado);

/// <summary>Las reglas del módulo, embebidas en el ensamblado (generadas con tools/proyecciones/exportar_reglas.py).</summary>
public sealed class ReglasProyeccion
{
    public IReadOnlyList<ReglaDocumento> Documentos { get; }
    public IReadOnlyList<ReglaConcepto> Conceptos { get; }
    public IReadOnlyList<ReglaColumna> Columnas { get; }
    public IReadOnlyDictionary<string, decimal> Parametros { get; }

    public ReglasProyeccion(
        IReadOnlyList<ReglaDocumento> documentos,
        IReadOnlyList<ReglaConcepto> conceptos,
        IReadOnlyList<ReglaColumna> columnas,
        IReadOnlyDictionary<string, decimal> parametros)
    {
        Documentos = documentos;
        Conceptos = conceptos;
        Columnas = columnas;
        Parametros = parametros;
    }

    public IEnumerable<ReglaConcepto> ConceptosDe(string tipoDocumento) =>
        Conceptos.Where(c => string.Equals(c.Documento, tipoDocumento, StringComparison.OrdinalIgnoreCase));

    public ReglaColumna Columna(string codigo) =>
        Columnas.FirstOrDefault(c => c.Codigo == codigo)
        ?? throw new KeyNotFoundException($"No hay regla para la columna {codigo}.");

    private static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    private static readonly Lazy<ReglasProyeccion> Embebidas = new(CargarEmbebidas);

    /// <summary>Reglas embebidas (las mismas para todos los clientes).</summary>
    public static ReglasProyeccion Cargar() => Embebidas.Value;

    private static ReglasProyeccion CargarEmbebidas()
    {
        var asm = typeof(ReglasProyeccion).Assembly;
        T Leer<T>(string archivo)
        {
            var nombre = asm.GetManifestResourceNames().SingleOrDefault(n => n.EndsWith($".Reglas.{archivo}", StringComparison.Ordinal))
                         ?? throw new InvalidOperationException($"Falta la regla embebida {archivo}.");
            using var s = asm.GetManifestResourceStream(nombre)!;
            return JsonSerializer.Deserialize<T>(s, Opciones)
                   ?? throw new InvalidOperationException($"La regla {archivo} está vacía.");
        }

        return new ReglasProyeccion(
            Leer<List<ReglaDocumento>>("documentos.json"),
            Leer<List<ReglaConcepto>>("conceptos.json"),
            Leer<List<ReglaColumna>>("columnas.json"),
            Leer<Dictionary<string, decimal>>("parametros.json"));
    }
}
