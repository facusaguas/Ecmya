namespace EMCYA.Modulos.Proyecciones.Comun;

/// <summary>
/// Representa un CUIT argentino normalizado (11 dígitos sin guiones).
/// </summary>
public readonly record struct Cuit
{
    /// <summary>CUIT normalizado (11 dígitos sin guiones).</summary>
    public string Valor { get; }

    /// <summary>CUIT formateado con guiones: "30-71825983-1".</summary>
    public string Formateado => Formatear(Valor);

    public Cuit(string cuit)
    {
        var normalizado = Normalizar(cuit);
        if (normalizado == null)
            throw new ArgumentException($"El CUIT '{cuit}' no tiene 11 dígitos", nameof(cuit));
        
        Valor = normalizado;
    }

    /// <summary>Los 11 dígitos del CUIT, o null si no tiene 11 dígitos.</summary>
    public static string? Normalizar(string? cuit)
    {
        var d = Texto.SoloDigitos(cuit);
        return d.Length == 11 ? d : null;
    }

    /// <summary>"30-71825983-1". Si no es un CUIT de 11 dígitos, devuelve el texto como vino.</summary>
    public static string Formatear(string? cuit)
    {
        var d = Normalizar(cuit);
        return d is null ? (cuit ?? string.Empty) : $"{d[..2]}-{d[2..10]}-{d[10]}";
    }

    public override string ToString() => Formateado;
}
