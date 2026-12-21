using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Zapateria.Infrastructure.Persistence;

namespace Zapateria.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var conexion = configuration.GetConnectionString("Zapateria")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'Zapateria'.");

        services.AddDbContext<ZapateriaDbContext>(options =>
            options.UseNpgsql(conexion).UseSnakeCaseNamingConvention());

        return services;
    }
}
