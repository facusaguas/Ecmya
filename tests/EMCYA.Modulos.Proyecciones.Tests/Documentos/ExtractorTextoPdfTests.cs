using System.Security.Cryptography;
using System.Text.RegularExpressions;
using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Tests.Infra;

namespace EMCYA.Modulos.Proyecciones.Tests.Documentos;

/// <summary>
/// Texto de referencia (golden): el texto que arma PdfPig tiene que ser el mismo que daba pdfplumber en el Python,
/// porque las reglas buscan renglones. Riesgo 1 de design.md sección 13.
/// </summary>
public class ExtractorTextoPdfTests(ITestOutputHelper salida)
{
    private static string Comparable(string linea) => Regex.Replace(linea.Trim(), @"\s+", " ");

    private static (List<(string Ruta, string Sha)> Pdfs, string Carpeta) Referencias(Func<string, bool> filtro)
    {
        var carpeta = CarpetaPruebas.Requerida();
        var refs = CarpetaPruebas.CarpetaReferenciaTexto(carpeta);
        if (refs is null) Assert.Skip("Falta el texto de referencia (tools/pruebas/exportar_texto_referencia.py).");
        var lista = File.ReadAllLines(Path.Combine(refs!, "indice.tsv"))
            .Where(l => l.Length > 0)
            .Select(l => l.Split('\t'))
            .Where(c => filtro(c[1]))
            .Select(c => (Ruta: Path.Combine(carpeta.Entrada, c[1].Replace('/', Path.DirectorySeparatorChar)), Sha: c[0]))
            .Where(x => File.Exists(x.Ruta))
            .ToList();
        if (lista.Count == 0) Assert.Skip("No hay PDF de referencia para este filtro.");
        return (lista, refs);
    }

    private int CompararTodos(List<(string Ruta, string Sha)> pdfs, string carpetaRef, int mostrar)
    {
        var distintos = 0;
        foreach (var (ruta, sha) in pdfs)
        {
            var bytes = File.ReadAllBytes(ruta);
            Assert.Equal(sha, Convert.ToHexStringLower(SHA256.HashData(bytes)));
            var esperado = File.ReadAllText(Path.Combine(carpetaRef, sha + ".txt")).Split('\n')
                .Select(Comparable).Where(l => l.Length > 0).ToList();
            var real = ExtractorTextoPdf.Extraer(bytes).Lineas.Select(Comparable).Where(l => l.Length > 0).ToList();
            if (esperado.SequenceEqual(real)) continue;
            distintos++;
            if (distintos > mostrar) continue;
            salida.WriteLine($"DISTINTO: {Path.GetFileName(ruta)} ({esperado.Count} renglones pdfplumber, {real.Count} PdfPig)");
            for (var i = 0; i < Math.Max(esperado.Count, real.Count); i++)
            {
                var e = i < esperado.Count ? esperado[i] : "<nada>";
                var r = i < real.Count ? real[i] : "<nada>";
                if (e == r) continue;
                salida.WriteLine($"  [{i}] pdfplumber: {e}");
                salida.WriteLine($"  [{i}] PdfPig    : {r}");
                break;
            }
        }
        salida.WriteLine($"{pdfs.Count - distintos} de {pdfs.Count} PDF con el mismo texto.");
        return distintos;
    }

    [Fact]
    public void Salud_Publica_F621_mismo_texto_que_pdfplumber()
    {
        var (pdfs, refs) = Referencias(r => Regex.IsMatch(r, "salud publica|f\\.?621", RegexOptions.IgnoreCase));
        Assert.Equal(0, CompararTodos(pdfs, refs, 5));
    }

    /// <summary>Informativa: cuántos PDF de todos los tipos dan el mismo texto (sirve para las fases siguientes).</summary>
    [Fact(Explicit = true)]
    public void Todos_los_PDF_informe()
    {
        var (pdfs, refs) = Referencias(_ => true);
        CompararTodos(pdfs, refs, 40);
    }
}
