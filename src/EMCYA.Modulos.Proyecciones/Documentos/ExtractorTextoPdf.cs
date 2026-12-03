using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace EMCYA.Modulos.Proyecciones.Documentos;

/// <summary>
/// Texto de un PDF renglón por renglón, armado como pdfplumber.extract_text() (tolerancia de 3 puntos en x e y),
/// que es lo que usaban las reglas del sistema Python:
/// 1. las letras se agrupan en renglones por su altura (dos letras están en el mismo renglón si su "top" difiere
///    3 puntos o menos de la anterior, encadenado);
/// 2. dentro del renglón se ordenan de izquierda a derecha y se corta una palabra en cada espacio o cuando hay un
///    hueco de más de 3 puntos;
/// 3. las palabras se vuelven a agrupar por altura y se unen con un espacio.
/// Si cambia esta forma de armar el texto hay que cambiar <see cref="Version"/> (el texto guardado se vuelve a leer).
/// </summary>
public static class ExtractorTextoPdf
{
    public const string Version = "pdfpig-0.1.16/lineas-v1";

    private const double Tolerancia = 3.0;

    private sealed record Letra(string Texto, double X0, double X1, double Top, bool Blanco);

    private sealed record Palabra(string Texto, double X0, double Top);

    public static DocumentoTexto Extraer(byte[] pdf)
    {
        using var doc = PdfDocument.Open(pdf);
        var lineas = new List<string>();
        var paginas = 0;
        foreach (var pagina in doc.GetPages())
        {
            paginas++;
            lineas.AddRange(LineasDePagina(pagina));
        }
        return new DocumentoTexto(lineas, paginas);
    }

    private static IEnumerable<string> LineasDePagina(Page pagina)
    {
        var letras = new List<Letra>();
        foreach (var l in pagina.Letters)
        {
            if (string.IsNullOrEmpty(l.Value)) continue;
            if (l.TextOrientation != TextOrientation.Horizontal) continue;  // texto girado: las DDJJ no lo usan
            var x0 = l.StartBaseLine.X;
            var x1 = Math.Max(l.EndBaseLine.X, x0 + Math.Max(l.Width, 0));
            // pdfplumber usa el borde de arriba de la caja de la letra; con la línea de base y el tamaño se llega
            // al mismo agrupamiento (las letras de un renglón comparten base y tamaño).
            var top = pagina.Height - l.StartBaseLine.Y - 0.8 * l.PointSize;
            letras.Add(new Letra(l.Value, x0, x1, top, string.IsNullOrWhiteSpace(l.Value)));
        }
        if (letras.Count == 0) yield break;

        var palabras = new List<Palabra>();
        foreach (var renglon in Agrupar(letras, l => l.Top))
            palabras.AddRange(Palabras(renglon.OrderBy(l => l.X0).ToList()));

        foreach (var renglon in Agrupar(palabras, p => p.Top))
        {
            var texto = string.Join(' ', renglon.OrderBy(p => p.X0).Select(p => p.Texto));
            if (texto.Length > 0) yield return texto;
        }
    }

    private static IEnumerable<Palabra> Palabras(List<Letra> renglon)
    {
        var actual = new StringBuilder();
        double x0 = 0, top = 0, finAnterior = 0, iniAnterior = 0;
        foreach (var l in renglon)
        {
            if (l.Blanco)
            {
                if (actual.Length > 0) { yield return new Palabra(actual.ToString(), x0, top); actual.Clear(); }
                continue;
            }
            if (actual.Length > 0 && (l.X0 > finAnterior + Tolerancia || l.X1 < iniAnterior))
            {
                yield return new Palabra(actual.ToString(), x0, top);
                actual.Clear();
            }
            if (actual.Length == 0) { x0 = l.X0; top = l.Top; }
            else top = Math.Min(top, l.Top);
            actual.Append(l.Texto);
            finAnterior = l.X1;
            iniAnterior = l.X0;
        }
        if (actual.Length > 0) yield return new Palabra(actual.ToString(), x0, top);
    }

    /// <summary>Igual que pdfplumber.utils.cluster_objects: ordena por la clave y corta cuando el salto supera la tolerancia.</summary>
    private static List<List<T>> Agrupar<T>(IEnumerable<T> objetos, Func<T, double> clave)
    {
        var grupos = new List<List<T>>();
        double? ultimo = null;
        foreach (var o in objetos.OrderBy(clave))
        {
            var v = clave(o);
            if (ultimo is null || v - ultimo.Value > Tolerancia) grupos.Add([]);
            grupos[^1].Add(o);
            ultimo = v;
        }
        return grupos;
    }
}
