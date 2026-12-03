using System.Globalization;
using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.Reglas;

/// <summary>
/// Evalúa las cuentas de la hoja COLUMNAS (ej. "F931_351 + F931_352 + F931_360"). Solo acepta números, nombres de
/// conceptos, + - * / y paréntesis, igual que calculos.py del Python. Cualquier otra cosa es un error.
/// </summary>
public static class EvaluadorCuentas
{
    /// <summary>Nombres de conceptos o parámetros que usa la cuenta.</summary>
    public static IReadOnlySet<string> NombresUsados(string cuenta)
    {
        var nombres = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in Tokenizar(cuenta))
            if (t.Tipo == TipoToken.Nombre) nombres.Add(t.Texto);
        return nombres;
    }

    /// <summary>Resultado redondeado a centavos.</summary>
    public static decimal Evaluar(string cuenta, IReadOnlyDictionary<string, decimal> valores)
    {
        var tokens = Tokenizar(cuenta);
        var pos = 0;
        var valor = Expresion(tokens, ref pos, valores, cuenta);
        if (pos != tokens.Count)
            throw new FormatException($"Cuenta mal escrita (sobra '{tokens[pos].Texto}'): {cuenta}");
        return NumeroAr.Redondear(valor);
    }

    private enum TipoToken { Numero, Nombre, Operador, Abre, Cierra }

    private readonly record struct Token(TipoToken Tipo, string Texto);

    private static List<Token> Tokenizar(string cuenta)
    {
        if (string.IsNullOrWhiteSpace(cuenta))
            throw new FormatException("La cuenta está vacía.");
        var tokens = new List<Token>();
        var i = 0;
        while (i < cuenta.Length)
        {
            var c = cuenta[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            if (c is '+' or '-' or '*' or '/') { tokens.Add(new Token(TipoToken.Operador, c.ToString())); i++; continue; }
            if (c == '(') { tokens.Add(new Token(TipoToken.Abre, "(")); i++; continue; }
            if (c == ')') { tokens.Add(new Token(TipoToken.Cierra, ")")); i++; continue; }
            if (char.IsAsciiDigit(c) || c == '.')
            {
                var ini = i;
                while (i < cuenta.Length && (char.IsAsciiDigit(cuenta[i]) || cuenta[i] == '.')) i++;
                tokens.Add(new Token(TipoToken.Numero, cuenta[ini..i]));
                continue;
            }
            if (char.IsAsciiLetter(c) || c == '_')
            {
                var ini = i;
                while (i < cuenta.Length && (char.IsAsciiLetterOrDigit(cuenta[i]) || cuenta[i] == '_')) i++;
                tokens.Add(new Token(TipoToken.Nombre, cuenta[ini..i]));
                continue;
            }
            throw new FormatException($"Operación no permitida en la cuenta ('{c}'): {cuenta}");
        }
        return tokens;
    }

    // expresion := termino (('+'|'-') termino)*
    private static decimal Expresion(List<Token> t, ref int pos, IReadOnlyDictionary<string, decimal> v, string cuenta)
    {
        var res = Termino(t, ref pos, v, cuenta);
        while (pos < t.Count && t[pos].Tipo == TipoToken.Operador && t[pos].Texto is "+" or "-")
        {
            var op = t[pos++].Texto;
            var der = Termino(t, ref pos, v, cuenta);
            res = op == "+" ? res + der : res - der;
        }
        return res;
    }

    // termino := factor (('*'|'/') factor)*
    private static decimal Termino(List<Token> t, ref int pos, IReadOnlyDictionary<string, decimal> v, string cuenta)
    {
        var res = Factor(t, ref pos, v, cuenta);
        while (pos < t.Count && t[pos].Tipo == TipoToken.Operador && t[pos].Texto is "*" or "/")
        {
            var op = t[pos++].Texto;
            var der = Factor(t, ref pos, v, cuenta);
            if (op == "/" && der == 0m) throw new DivideByZeroException($"División por cero en la cuenta: {cuenta}");
            res = op == "*" ? res * der : res / der;
        }
        return res;
    }

    // factor := '-' factor | numero | nombre | '(' expresion ')'
    private static decimal Factor(List<Token> t, ref int pos, IReadOnlyDictionary<string, decimal> v, string cuenta)
    {
        if (pos >= t.Count) throw new FormatException($"La cuenta termina antes de tiempo: {cuenta}");
        var tok = t[pos++];
        switch (tok.Tipo)
        {
            case TipoToken.Operador when tok.Texto == "-":
                return -Factor(t, ref pos, v, cuenta);
            case TipoToken.Numero:
                return decimal.Parse(tok.Texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
            case TipoToken.Nombre:
                return v.TryGetValue(tok.Texto, out var x)
                    ? x
                    : throw new KeyNotFoundException($"Falta el valor de {tok.Texto} para la cuenta: {cuenta}");
            case TipoToken.Abre:
                var res = Expresion(t, ref pos, v, cuenta);
                if (pos >= t.Count || t[pos].Tipo != TipoToken.Cierra)
                    throw new FormatException($"Falta cerrar un paréntesis en la cuenta: {cuenta}");
                pos++;
                return res;
            default:
                throw new FormatException($"Cuenta mal escrita ('{tok.Texto}'): {cuenta}");
        }
    }
}
