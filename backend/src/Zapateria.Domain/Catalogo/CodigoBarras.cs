using System.Globalization;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Códigos de barras de las variantes. Los de fábrica pueden ser EAN-13, UPC-A, EAN-8 u otros, así que solo se
/// exige que sean dígitos de largo razonable. Los internos son EAN-13 con prefijo 2, el rango reservado para uso
/// dentro de la tienda: cualquier lector los reconoce y no chocan con los de fábrica.
/// </summary>
public static class CodigoBarras
{
    public const int LongitudMinima = 8;
    public const int LongitudMaxima = 14;
    public const int LongitudEan13 = 13;
    public const char PrefijoInterno = '2';

    /// <summary>Cuántos dígitos del EAN-13 interno quedan para el correlativo (13 menos prefijo y verificador).</summary>
    public const int DigitosCorrelativo = LongitudEan13 - 2;

    public const long CorrelativoMaximo = 99_999_999_999;

    /// <summary>Expresión equivalente, para el CHECK de la base de datos.</summary>
    public const string PatronSql = "^[0-9]{8,14}$";

    public static string? Normalizar(string? codigo) => string.IsNullOrWhiteSpace(codigo) ? null : codigo.Trim();

    public static bool EsValido(string? codigo)
    {
        var normalizado = Normalizar(codigo);
        return normalizado is { Length: >= LongitudMinima and <= LongitudMaxima } && normalizado.All(char.IsAsciiDigit);
    }

    /// <summary>Arma el EAN-13 interno a partir de un correlativo (que da una secuencia de la base de datos).</summary>
    public static string GenerarInterno(long correlativo)
    {
        if (correlativo is < 1 or > CorrelativoMaximo)
        {
            throw new ArgumentOutOfRangeException(nameof(correlativo), correlativo, "El correlativo no cabe en un EAN-13 interno.");
        }

        var sinVerificador = PrefijoInterno + correlativo.ToString(CultureInfo.InvariantCulture).PadLeft(DigitosCorrelativo, '0');
        return sinVerificador + DigitoVerificadorEan13(sinVerificador);
    }

    /// <summary>Si tiene la forma de los que genera el sistema: EAN-13 válido que empieza con el prefijo interno.</summary>
    public static bool EsInterno(string? codigo) =>
        Normalizar(codigo) is { } normalizado && normalizado[0] == PrefijoInterno && EsEan13Valido(normalizado);

    /// <summary>Si un código de 13 dígitos tiene bien su dígito verificador (sirve para avisar de un error al escribirlo).</summary>
    public static bool EsEan13Valido(string codigo) =>
        codigo.Length == LongitudEan13
        && codigo.All(char.IsAsciiDigit)
        && codigo[^1] == DigitoVerificadorEan13(codigo[..^1]);

    /// <summary>Dígito verificador EAN-13: suma de los 12 dígitos con pesos 1 y 3 alternados, llevada a la decena siguiente.</summary>
    public static char DigitoVerificadorEan13(string doceDigitos)
    {
        var suma = 0;
        for (var i = 0; i < doceDigitos.Length; i++)
        {
            var digito = doceDigitos[i] - '0';
            suma += i % 2 == 0 ? digito : digito * 3;
        }

        return (char)('0' + ((10 - (suma % 10)) % 10));
    }
}
