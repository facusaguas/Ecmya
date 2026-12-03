using System.Globalization;

namespace EMCYA.Modulos.Proyecciones.Comun;

/// <summary>Mes calendario (AAAA-MM).</summary>
public readonly record struct Periodo : IComparable<Periodo>
{
    public static readonly string[] NombresMes =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    ];

    public int Anio { get; }
    public int Mes { get; }

    public Periodo(int anio, int mes)
    {
        if (anio is < 2000 or > 2100) throw new ArgumentOutOfRangeException(nameof(anio), anio, "Año fuera de rango (2000 a 2100).");
        if (mes is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(mes), mes, "Mes fuera de rango (1 a 12).");
        Anio = anio;
        Mes = mes;
    }

    public DateOnly PrimerDia => new(Anio, Mes, 1);
    public DateOnly UltimoDia => new(Anio, Mes, DateTime.DaysInMonth(Anio, Mes));
    public string NombreMes => NombresMes[Mes - 1];

    public static Periodo Desde(DateOnly fecha) => new(fecha.Year, fecha.Month);

    public Periodo Siguiente() => Mes == 12 ? new Periodo(Anio + 1, 1) : new Periodo(Anio, Mes + 1);
    public Periodo Anterior() => Mes == 1 ? new Periodo(Anio - 1, 12) : new Periodo(Anio, Mes - 1);

    public static bool TryParse(string? texto, out Periodo periodo)
    {
        periodo = default;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        var partes = texto.Trim().Split('-');
        if (partes.Length != 2
            || !int.TryParse(partes[0], NumberStyles.None, CultureInfo.InvariantCulture, out var a)
            || !int.TryParse(partes[1], NumberStyles.None, CultureInfo.InvariantCulture, out var m)
            || a is < 2000 or > 2100 || m is < 1 or > 12)
            return false;
        periodo = new Periodo(a, m);
        return true;
    }

    public int CompareTo(Periodo otro) => (Anio * 12 + Mes).CompareTo(otro.Anio * 12 + otro.Mes);
    public static bool operator <(Periodo a, Periodo b) => a.CompareTo(b) < 0;
    public static bool operator >(Periodo a, Periodo b) => a.CompareTo(b) > 0;
    public static bool operator <=(Periodo a, Periodo b) => a.CompareTo(b) <= 0;
    public static bool operator >=(Periodo a, Periodo b) => a.CompareTo(b) >= 0;

    public override string ToString() => $"{Anio:D4}-{Mes:D2}";

    /// <summary>"agosto 2026".</summary>
    public string Texto() => $"{NombreMes} {Anio}";
}

/// <summary>Reglas de ejercicios: a qué ejercicio pertenece un mes y cuáles son sus 12 meses.</summary>
public static class Ejercicios
{
    /// <summary>Año de cierre del ejercicio de un período: el mismo año si mes &lt;= mes de cierre; si no, el siguiente.</summary>
    public static int AnioCierre(Periodo periodo, int mesCierre)
    {
        ValidarMesCierre(mesCierre);
        return periodo.Mes <= mesCierre ? periodo.Anio : periodo.Anio + 1;
    }

    /// <summary>Los 12 meses del ejercicio que cierra en <paramref name="mesCierre"/>/<paramref name="anioCierre"/>.</summary>
    public static IReadOnlyList<Periodo> MesesDelEjercicio(int anioCierre, int mesCierre)
    {
        ValidarMesCierre(mesCierre);
        var primero = mesCierre == 12 ? new Periodo(anioCierre, 1) : new Periodo(anioCierre - 1, mesCierre + 1);
        var meses = new List<Periodo>(12);
        for (var p = primero; meses.Count < 12; p = p.Siguiente())
            meses.Add(p);
        return meses;
    }

    /// <summary>"septiembre 2025 a agosto 2026".</summary>
    public static string TextoEjercicio(int anioCierre, int mesCierre)
    {
        var meses = MesesDelEjercicio(anioCierre, mesCierre);
        return $"{meses[0].Texto()} a {meses[^1].Texto()}";
    }

    /// <summary>Nombre de la proyección: "Proyeccion &lt;año del último mes&gt; - &lt;EMPRESA&gt;".</summary>
    public static string NombreProyeccion(int anioCierre, string empresa) => $"Proyeccion {anioCierre} - {empresa.Trim()}";

    private static void ValidarMesCierre(int mesCierre)
    {
        if (mesCierre is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(mesCierre), mesCierre, "El mes de cierre tiene que estar entre 1 y 12.");
    }
}
