namespace Zapateria.Api.Seguridad;

/// <summary>
/// El token de renovación viaja solo en esta cookie: HttpOnly (JavaScript no la lee), Secure y SameSite=Strict,
/// y limitada a las rutas de autenticación para que no se envíe en ninguna otra petición.
/// </summary>
public static class CookieRefresco
{
    public const string Nombre = "ceniza_refresco";
    public const string Ruta = "/api/autenticacion";

    public static string? Leer(HttpRequest request) => request.Cookies[Nombre];

    public static void Escribir(HttpResponse response, string valor, DateTime expiraEn) =>
        response.Cookies.Append(Nombre, valor, Opciones(expiraEn));

    public static void Borrar(HttpResponse response) => response.Cookies.Delete(Nombre, Opciones(expiraEn: null));

    private static CookieOptions Opciones(DateTime? expiraEn) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Ruta,
        Expires = expiraEn,
        IsEssential = true,
    };
}
