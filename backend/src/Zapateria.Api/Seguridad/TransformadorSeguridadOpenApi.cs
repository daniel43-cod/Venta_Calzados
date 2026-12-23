using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Zapateria.Api.Seguridad;

/// <summary>Declara el token Bearer en la documentación para poder probar los endpoints protegidos desde /scalar.</summary>
internal sealed class TransformadorSeguridadOpenApi : IOpenApiDocumentTransformer
{
    private const string Esquema = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[Esquema] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Token de acceso que devuelve POST /api/autenticacion/inicio-sesion.",
        };

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(Esquema, document)] = [],
        });

        return Task.CompletedTask;
    }
}
