using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Infrastructure.Persistence;
using Zapateria.Infrastructure.Seguridad;

namespace Zapateria.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var conexion = configuration.GetConnectionString("Zapateria");
        if (string.IsNullOrWhiteSpace(conexion))
        {
            throw new InvalidOperationException("Falta la cadena de conexión 'Zapateria' (ConnectionStrings:Zapateria).");
        }

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditoriaInterceptor>();
        services.AddDbContext<ZapateriaDbContext>((proveedor, options) => options
            .UseNpgsql(conexion, npgsql => npgsql.MigrationsHistoryTable("historial_migraciones"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>()));
        services.AddScoped<IZapateriaDbContext>(proveedor => proveedor.GetRequiredService<ZapateriaDbContext>());

        services.AddSingleton<IHasherContrasenas, HasherContrasenas>();
        services.AddSingleton<IGeneradorTokens, GeneradorTokens>();
        services.AddOptions<OpcionesSuperadmin>().Bind(configuration.GetSection(OpcionesSuperadmin.Seccion));
        services.AddOptions<OpcionesSesion>().Bind(configuration.GetSection(OpcionesSesion.Seccion));
        services.AddOptions<OpcionesJwt>()
            .Bind(configuration.GetSection(OpcionesJwt.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
