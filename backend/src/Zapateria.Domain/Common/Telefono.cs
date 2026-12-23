namespace Zapateria.Domain.Common;

/// <summary>Regla de todo teléfono del sistema: exactamente 8 dígitos, solo números.</summary>
public static class Telefono
{
    public const int Longitud = 8;

    /// <summary>Expresión equivalente, para el CHECK de la base de datos.</summary>
    public const string PatronSql = "^[0-9]{8}$";

    public static bool EsValido(string? valor) =>
        valor is { Length: Longitud } && valor.All(char.IsAsciiDigit);
}
