namespace Zapateria.Domain.Common;

/// <summary>
/// Regla del nombre de usuario con el que se inicia sesión: de 3 a 30 caracteres, solo letras sin tildes,
/// números, punto y guion bajo. Se guarda en minúsculas, así el único no distingue mayúsculas.
/// </summary>
public static class NombreUsuario
{
    public const int LongitudMinima = 3;
    public const int LongitudMaxima = 30;

    /// <summary>Expresión equivalente, para el CHECK de la base de datos (ya en minúsculas).</summary>
    public const string PatronSql = "^[a-z0-9._]{3,30}$";

    public static string Normalizar(string nombreUsuario) => nombreUsuario.Trim().ToLowerInvariant();

    /// <summary>Valida el nombre ya normalizado; acepta mayúsculas en la entrada porque se pasan a minúsculas.</summary>
    public static bool EsValido(string? nombreUsuario)
    {
        if (nombreUsuario is null)
        {
            return false;
        }

        var normalizado = Normalizar(nombreUsuario);
        return normalizado.Length is >= LongitudMinima and <= LongitudMaxima
            && normalizado.All(EsCaracterPermitido);
    }

    private static bool EsCaracterPermitido(char c) => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '.' or '_';
}
