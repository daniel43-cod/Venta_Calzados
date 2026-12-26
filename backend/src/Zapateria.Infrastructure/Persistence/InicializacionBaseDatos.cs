using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zapateria.Application.Catalogo;
using Zapateria.Application.Usuarios;

namespace Zapateria.Infrastructure.Persistence;

public static class InicializacionBaseDatos
{
    /// <summary>
    /// Verifica que la base esté al día, sincroniza permisos y superadmin, y en la primera instalación siembra tallas y colores.
    /// Las migraciones no se aplican solas: se revisan y se aplican a mano (o en el despliegue, tras un respaldo).
    /// </summary>
    public static async Task InicializarBaseDatosAsync(this IServiceProvider servicios, CancellationToken cancellationToken)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>();

        var pendientes = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pendientes.Count > 0)
        {
            throw new InvalidOperationException(
                $"La base de datos tiene migraciones pendientes ({string.Join(", ", pendientes)}). " +
                "Revísalas y aplícalas con: dotnet ef database update -p src/Zapateria.Infrastructure -s src/Zapateria.Api");
        }

        await alcance.ServiceProvider.GetRequiredService<IInicializadorSeguridad>().EjecutarAsync(cancellationToken);
        await alcance.ServiceProvider.GetRequiredService<IInicializadorCatalogo>().EjecutarAsync(cancellationToken);
    }
}
