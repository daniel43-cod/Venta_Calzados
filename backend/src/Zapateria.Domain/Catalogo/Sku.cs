namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Código interno de la variante: código del producto, abreviatura del color y talla, separados por guion
/// (RX-NEG-40). Se propone solo y se puede editar; es único en todo el catálogo.
/// </summary>
public static class Sku
{
    public const int LongitudMaxima = 30;
    public const char Separador = '-';

    /// <summary>Mayúsculas, números, punto y guion. Expresión para el CHECK de la base de datos.</summary>
    public const string PatronSql = "^[A-Z0-9.-]{1,30}$";

    public static string Proponer(string codigoProducto, string abreviaturaColor, string codigoTalla) =>
        Normalizar(string.Join(Separador, codigoProducto, abreviaturaColor, codigoTalla));

    public static string Normalizar(string sku) => sku.Trim().ToUpperInvariant();

    public static bool EsValido(string? sku)
    {
        if (sku is null)
        {
            return false;
        }

        var normalizado = Normalizar(sku);
        return normalizado.Length is >= 1 and <= LongitudMaxima
            && normalizado.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c is '.' or Separador);
    }
}
