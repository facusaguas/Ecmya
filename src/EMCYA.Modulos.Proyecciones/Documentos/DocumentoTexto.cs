namespace EMCYA.Modulos.Proyecciones.Documentos;

/// <summary>Texto de un documento, un renglón por línea (como lo devuelve pdfplumber.extract_text en el Python).</summary>
public sealed class DocumentoTexto
{
    public IReadOnlyList<string> Lineas { get; }
    public int Paginas { get; }
    public bool UsaOcr { get; }

    public DocumentoTexto(IReadOnlyList<string> lineas, int paginas = 1, bool usaOcr = false)
    {
        Lineas = lineas;
        Paginas = paginas;
        UsaOcr = usaOcr;
    }

    public bool TieneTexto => Lineas.Any(l => !string.IsNullOrWhiteSpace(l));

    public static DocumentoTexto DesdeTexto(string texto, int paginas = 1, bool usaOcr = false) =>
        new(texto.Replace("\r\n", "\n").Split('\n'), paginas, usaOcr);

    public string ComoTexto() => string.Join('\n', Lineas);
}
