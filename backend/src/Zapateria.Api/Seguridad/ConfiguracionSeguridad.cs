using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Zapateria.Domain.Seguridad;
using Zapateria.Infrastructure.Seguridad;

namespace Zapateria.Api.Seguridad;

/// <summary>Límites de peticiones por IP (sección "LimitesPeticiones").</summary>
public sealed class OpcionesLimitesPeticiones
{
    public const string Seccion = "LimitesPeticiones";

    public int InicioSesionPorMinuto { get; init; } = 10;
    public int RenovacionPorMinuto { get; init; } = 30;
}

public static class ConfiguracionSeguridad
{
    public const string PoliticaLimiteInicioSesion = "limite-inicio-sesion";
    public const string PoliticaLimiteRenovacion = "limite-renovacion";

    /// <summary>Margen para diferencias de reloj al validar el vencimiento del token.</summary>
    private static readonly TimeSpan ToleranciaReloj = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddSeguridadApi(this IServiceCollection services, IConfiguration configuration)
    {
        AgregarAutenticacion(services);
        AgregarAutorizacion(services);
        AgregarLimitesDePeticiones(services, configuration);
        return services;
    }

    private static void AgregarAutenticacion(IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<OpcionesJwt>>((bearer, jwt) =>
            {
                // Los claims quedan con sus nombres originales ("sub"), sin traducirlos a los de Microsoft.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Value.Emisor,
                    ValidateAudience = true,
                    ValidAudience = jwt.Value.Audiencia,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.Value.ClaveDeFirma(),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = ToleranciaReloj,
                };
            });
    }

    private static void AgregarAutorizacion(IServiceCollection services)
    {
        services.AddScoped<IAuthorizationHandler, ManejadorAutorizacion>();
        services.AddAuthorizationBuilder()
            .SetDefaultPolicy(SesionActiva())
            // Denegar por defecto: un endpoint sin [AllowAnonymous] ni permiso exige al menos una sesión activa.
            .SetFallbackPolicy(SesionActiva())
            .AgregarPoliticasDePermisos();
    }

    private static AuthorizationPolicy SesionActiva() => new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .AddRequirements(new RequisitoUsuarioActivo())
        .Build();

    private static AuthorizationBuilder AgregarPoliticasDePermisos(this AuthorizationBuilder builder)
    {
        foreach (var permiso in Permisos.Todos)
        {
            builder.AddPolicy(permiso, politica => politica
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser()
                .AddRequirements(new RequisitoPermiso(permiso)));
        }

        return builder;
    }

    private static void AgregarLimitesDePeticiones(IServiceCollection services, IConfiguration configuration)
    {
        var limites = configuration.GetSection(OpcionesLimitesPeticiones.Seccion).Get<OpcionesLimitesPeticiones>()
            ?? new OpcionesLimitesPeticiones();

        services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.AddPolicy(PoliticaLimiteInicioSesion, contexto => PorIp(contexto, limites.InicioSesionPorMinuto));
            opciones.AddPolicy(PoliticaLimiteRenovacion, contexto => PorIp(contexto, limites.RenovacionPorMinuto));
            opciones.OnRejected = async (rechazo, cancellationToken) =>
            {
                var http = rechazo.HttpContext;
                await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = http,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Demasiadas peticiones",
                        Detail = "Hiciste demasiados intentos seguidos. Espera un minuto e intenta de nuevo.",
                    },
                });
            };
        });
    }

    private static RateLimitPartition<string> PorIp(HttpContext contexto, int permitidasPorMinuto) =>
        RateLimitPartition.GetFixedWindowLimiter(
            contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitidasPorMinuto,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });
}
