namespace Zapateria.Domain.Common;

/// <summary>
/// NIT de Guatemala: dígitos y un dígito verificador al final (un número o K), comprobado con la regla de módulo 11
/// de la SAT. Se acepta escrito con guiones o espacios ("1234567-9") y se guarda limpio y en mayúsculas ("12345679").
/// </summary>
public static class Nit
{
    /// <summary>Con el verificador. Los NIT de la SAT tienen menos; el margen cubre los que crezcan.</summary>
    public const int LongitudMaxima = 13;
    public const int LongitudMinima = 2;

    /// <summary>Forma guardada, para el CHECK de la base de datos (el verificador no se comprueba allí).</summary>
    public const string PatronSql = "^[0-9]+[0-9K]$";

    private const int Modulo = 11;
    private const int PesoMinimo = 2;
    private const int ValorDeK = 10;

    /// <summary>Sin espacios ni guiones y en mayúsculas; nulo si viene vacío.</summary>
    public static string? Normalizar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        return string.Concat(valor.Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();
    }

    /// <summary>Un NIT ya normalizado, con su dígito verificador correcto.</summary>
    public static bool EsValido(string? normalizado)
    {
        if (normalizado is not { Length: >= LongitudMinima and <= LongitudMaxima })
        {
            return false;
        }

        var cuerpo = normalizado[..^1];
        var verificador = normalizado[^1];
        return cuerpo.All(char.IsAsciiDigit) && verificador == CalcularVerificador(cuerpo);
    }

    /// <summary>
    /// Cada dígito se multiplica por su peso (el último por 2, el anterior por 3…); el verificador es
    /// (11 − suma mod 11) mod 11, y 10 se escribe K.
    /// </summary>
    private static char CalcularVerificador(string cuerpo)
    {
        var suma = 0;
        for (var i = 0; i < cuerpo.Length; i++)
        {
            var peso = cuerpo.Length - i + PesoMinimo - 1;
            suma += (cuerpo[i] - '0') * peso;
        }

        var resultado = (Modulo - (suma % Modulo)) % Modulo;
        return resultado == ValorDeK ? 'K' : (char)('0' + resultado);
    }
}
