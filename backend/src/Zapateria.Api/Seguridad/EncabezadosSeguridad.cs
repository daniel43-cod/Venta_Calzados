namespace Zapateria.Api.Seguridad;

/// <summary>Encabezados de seguridad en todas las respuestas de la API.</summary>
public static class EncabezadosSeguridad
{
    /// <summary>La API solo devuelve JSON: nada se ejecuta ni se incrusta en un marco.</summary>
    private const string PoliticaContenidoApi = "default-src 'none'; frame-ancestors 'none'";

    public static IApplicationBuilder UseEncabezadosSeguridad(this IApplicationBuilder app, IHostEnvironment entorno) =>
        app.Use(async (contexto, siguiente) =>
        {
            var encabezados = contexto.Response.Headers;
            encabezados.XContentTypeOptions = "nosniff";
            encabezados.XFrameOptions = "DENY";
            encabezados["Referrer-Policy"] = "no-referrer";

            // La documentación interactiva (/scalar, solo en desarrollo) necesita cargar scripts.
            if (!EsDocumentacion(contexto.Request.Path, entorno))
            {
                encabezados.ContentSecurityPolicy = PoliticaContenidoApi;
            }

            await siguiente(contexto);
        });

    private static bool EsDocumentacion(PathString ruta, IHostEnvironment entorno) =>
        entorno.IsDevelopment() && (ruta.StartsWithSegments("/scalar") || ruta.StartsWithSegments("/openapi"));
}
