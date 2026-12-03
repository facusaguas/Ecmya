namespace EMCYA.Modulos.Proyecciones.Tests.Infra;

/// <summary>
/// Carpeta de pruebas con documentos reales (design.md 12.1). Nunca está en el repositorio.
/// Se busca, en este orden:
///   1. la variable de entorno EMCYA_FIXTURES_DIR;
///   2. el archivo tests/EMCYA.Modulos.Proyecciones.Tests/.local/carpeta_pruebas.txt (una ruta, ignorado por git).
/// Acepta la estructura del servidor (entrada/, salida/, plantillas/) y también la carpeta del sistema Python tal
/// cual (entrada/, salida/, configuracion.xlsx), así en la PC de desarrollo no hace falta copiar los documentos.
/// El texto de referencia de pdfplumber se busca en EMCYA_REFERENCIA_TEXTO_DIR, en &lt;carpeta&gt;/referencia_texto o
/// en .local/referencia_texto del proyecto de pruebas.
/// Las pruebas que la necesitan se saltean (no fallan) si no está.
/// </summary>
public sealed class CarpetaPruebas
{
    public string Raiz { get; }
    public string Entrada => Path.Combine(Raiz, "entrada");
    public string Salida => Path.Combine(Raiz, "salida");

    private CarpetaPruebas(string raiz) => Raiz = raiz;

    public static string DirectorioProyecto
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "EMCYA.Modulos.Proyecciones.Tests.csproj")))
                dir = dir.Parent;
            return dir?.FullName ?? AppContext.BaseDirectory;
        }
    }

    public static CarpetaPruebas? Buscar()
    {
        var raiz = Environment.GetEnvironmentVariable("EMCYA_FIXTURES_DIR");
        if (string.IsNullOrWhiteSpace(raiz))
        {
            var archivo = Path.Combine(DirectorioProyecto, ".local", "carpeta_pruebas.txt");
            if (File.Exists(archivo)) raiz = File.ReadAllText(archivo).Trim();
        }
        return !string.IsNullOrWhiteSpace(raiz) && Directory.Exists(Path.Combine(raiz, "entrada"))
            ? new CarpetaPruebas(raiz)
            : null;
    }

    /// <summary>La carpeta, o saltea la prueba si no está configurada.</summary>
    public static CarpetaPruebas Requerida()
    {
        var c = Buscar();
        if (c is null)
            Assert.Skip("No hay carpeta de pruebas con documentos reales (EMCYA_FIXTURES_DIR o .local/carpeta_pruebas.txt).");
        return c!;
    }

    /// <summary>Ruta de un documento de entrada/, o saltea la prueba si no está.</summary>
    public string Documento(string rutaRelativa)
    {
        var ruta = Path.Combine(Entrada, rutaRelativa.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(ruta)) Assert.Skip($"Falta el documento de prueba entrada/{rutaRelativa}.");
        return ruta;
    }

    /// <summary>Todos los PDF de entrada/ (sin borrados, reemplazados ni bandeja).</summary>
    public IEnumerable<string> Pdfs() =>
        Directory.EnumerateFiles(Entrada, "*.pdf", SearchOption.AllDirectories)
            .Where(r =>
            {
                var partes = r.Split(Path.DirectorySeparatorChar).Select(p => p.ToLowerInvariant()).ToHashSet();
                return !partes.Contains("_borrados") && !partes.Contains("_reemplazados") && !partes.Contains("bandeja");
            })
            .OrderBy(r => r, StringComparer.Ordinal);

    public static string? CarpetaReferenciaTexto(CarpetaPruebas? carpeta)
    {
        var env = Environment.GetEnvironmentVariable("EMCYA_REFERENCIA_TEXTO_DIR");
        var candidatos = new[]
        {
            env,
            carpeta is null ? null : Path.Combine(carpeta.Raiz, "referencia_texto"),
            Path.Combine(DirectorioProyecto, ".local", "referencia_texto"),
        };
        return candidatos.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c) && File.Exists(Path.Combine(c!, "indice.tsv")));
    }
}
