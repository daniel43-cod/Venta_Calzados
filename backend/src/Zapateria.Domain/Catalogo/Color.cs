using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Color de una variante. La abreviatura forma parte del SKU (RX-NEG-40);
/// el código hexadecimal es opcional y sirve para dibujar el círculo del color real.
/// </summary>
public sealed class Color : Entidad
{
    public const int NombreLongitudMaxima = 40;
    public const int AbreviaturaLongitudMinima = 2;
    public const int AbreviaturaLongitudMaxima = 4;

    /// <summary>Expresiones equivalentes, para los CHECK de la base de datos.</summary>
    public const string PatronAbreviaturaSql = "^[A-Z0-9]{2,4}$";
    public const string PatronHexSql = "^#[0-9A-F]{6}$";

    private Color()
    {
    }

    public Color(string nombre, string abreviatura, string? hex)
    {
        Actualizar(nombre, abreviatura, hex);
        Activo = true;
    }

    public string Nombre { get; private set; } = string.Empty;
    public string Abreviatura { get; private set; } = string.Empty;
    public string? Hex { get; private set; }
    public bool Activo { get; private set; }

    public void Actualizar(string nombre, string abreviatura, string? hex)
    {
        Nombre = nombre.Trim();
        Abreviatura = NormalizarAbreviatura(abreviatura);
        Hex = NormalizarHex(hex);
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    public static string NormalizarAbreviatura(string abreviatura) => abreviatura.Trim().ToUpperInvariant();

    public static string? NormalizarHex(string? hex) =>
        string.IsNullOrWhiteSpace(hex) ? null : hex.Trim().ToUpperInvariant();

    public static bool AbreviaturaValida(string? abreviatura)
    {
        if (abreviatura is null)
        {
            return false;
        }

        var normalizada = NormalizarAbreviatura(abreviatura);
        return normalizada.Length is >= AbreviaturaLongitudMinima and <= AbreviaturaLongitudMaxima
            && normalizada.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c));
    }

    /// <summary>Vacío es válido (el color no tiene hex); si viene, debe ser #RRGGBB.</summary>
    public static bool HexValido(string? hex)
    {
        var normalizado = NormalizarHex(hex);
        return normalizado is null
            || (normalizado.Length == 7 && normalizado[0] == '#' && normalizado[1..].All(char.IsAsciiHexDigitUpper));
    }
}
