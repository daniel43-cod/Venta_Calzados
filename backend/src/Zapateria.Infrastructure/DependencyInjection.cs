using Amazon.S3;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Inventario.Revision;
using Zapateria.Application.Usuarios;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Infrastructure.Almacenamiento;
using Zapateria.Infrastructure.Imagenes;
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
            throw new InvalidOperationException("Falta la cadena de conexión 'Zapateria' (ConnectionStrings:Zapateria). En desarrollo va en user-secrets: ver el README.");
        }

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditoriaInterceptor>();
        services.AddDbContext<ZapateriaDbContext>((proveedor, options) => options
            .UseNpgsql(conexion, npgsql => npgsql.MigrationsHistoryTable("historial_migraciones"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(proveedor.GetRequiredService<AuditoriaInterceptor>()));
        services.AddScoped<IZapateriaDbContext>(proveedor => proveedor.GetRequiredService<ZapateriaDbContext>());
        services.AddScoped<ICorrelativoCodigosBarras, CorrelativoCodigosBarras>();
        services.AddScoped<IBloqueoExistencias, BloqueoExistencias>();
        services.AddScoped<IBloqueoCompras, BloqueoCompras>();

        services.AddSingleton<IHasherContrasenas, HasherContrasenas>();
        services.AddSingleton<IGeneradorTokens, GeneradorTokens>();
        services.AddOptions<OpcionesSuperadmin>().Bind(configuration.GetSection(OpcionesSuperadmin.Seccion));
        services.AddOptions<OpcionesSesion>().Bind(configuration.GetSection(OpcionesSesion.Seccion));
        services.AddOptions<OpcionesRevisionInventario>()
            .Bind(configuration.GetSection(OpcionesRevisionInventario.Seccion))
            .Validate(o => o.Hora is >= 0 and <= 23 && o.HorasMaximasSinRevisar > 0, "RevisionInventario: la hora va de 0 a 23 y las horas sin revisar son más de 0.")
            .ValidateOnStart();
        services.AddOptions<OpcionesJwt>()
            .Bind(configuration.GetSection(OpcionesJwt.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        AgregarAlmacenamiento(services, configuration);

        return services;
    }

    /// <summary>Fotos en S3 (RustFS en desarrollo) y su procesamiento con SkiaSharp.</summary>
    private static void AgregarAlmacenamiento(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OpcionesAlmacenamiento>()
            .Bind(configuration.GetSection(OpcionesAlmacenamiento.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Un solo cliente para toda la aplicación: es seguro entre hilos y reutiliza conexiones.
        services.AddSingleton<IAmazonS3>(proveedor => ClienteS3.Crear(proveedor.GetRequiredService<IOptions<OpcionesAlmacenamiento>>().Value));
        services.AddSingleton<IAlmacenamientoArchivos, AlmacenamientoS3>();
        services.AddSingleton<IProcesadorImagenes, ProcesadorImagenesSkia>();
    }
}
