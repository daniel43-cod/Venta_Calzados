using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Zapateria.Application;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios;
using Zapateria.Infrastructure;
using Zapateria.Infrastructure.Persistence;

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Arma los servicios reales (Application + Infrastructure) contra una base nueva y migrada.
/// Cada prueba recibe su propia base, así no dependen unas de otras.
/// </summary>
public abstract class BaseDePrueba(PostgresFixture postgres) : IAsyncLifetime
{
    public const string ContrasenaSuperadmin = "contrasena-de-prueba";

    private readonly UsuarioActualFijo _usuarioActual = new();
    private ServiceProvider? _servicios;

    protected IServiceProvider Servicios => _servicios ?? throw new InvalidOperationException("La prueba no se inicializó.");

    protected virtual Dictionary<string, string?> Configuracion() => new()
    {
        ["Superadmin:Nombre"] = "Dueño",
        ["Superadmin:Apellido"] = "Ceniza",
        ["Superadmin:Telefono"] = "55550000",
        ["Superadmin:Usuario"] = "Dueno.Ceniza",
        ["Superadmin:Contrasena"] = ContrasenaSuperadmin,
    };

    public async ValueTask InitializeAsync()
    {
        var configuracion = new Dictionary<string, string?>(RustfsFixture.ConfiguracionSinUso());
        foreach (var (clave, valor) in Configuracion())
        {
            configuracion[clave] = valor;
        }

        configuracion["ConnectionStrings:Zapateria"] = postgres.CadenaDeConexion($"prueba_{Guid.NewGuid():N}");

        var servicios = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IUsuarioActual>(_usuarioActual);
        servicios.AddApplication();
        servicios.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(configuracion).Build());
        _servicios = servicios.BuildServiceProvider(validateScopes: true);

        await using var alcance = _servicios.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>().Database.MigrateAsync(CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_servicios is not null)
        {
            await using var alcance = _servicios.CreateAsyncScope();
            await alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>().Database.EnsureDeletedAsync(CancellationToken.None);
            await _servicios.DisposeAsync();
        }
    }

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    /// <summary>Ejecuta la inicialización tal como lo hace la API al arrancar.</summary>
    protected Task InicializarAsync() => Servicios.InicializarBaseDatosAsync(CancellationToken);

    /// <summary>Abre un contexto nuevo (sin entidades en memoria), como una petición nueva.</summary>
    protected async Task<T> ConDbAsync<T>(Func<ZapateriaDbContext, Task<T>> accion)
    {
        await using var alcance = Servicios.CreateAsyncScope();
        return await accion(alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>());
    }

    protected Task ConDbAsync(Func<ZapateriaDbContext, Task> accion) =>
        ConDbAsync(async db =>
        {
            await accion(db);
            return true;
        });

    protected T Servicio<T>() where T : notnull => Servicios.GetRequiredService<T>();

    /// <summary>A partir de aquí, lo que se guarde queda a nombre de ese usuario (null: sin sesión, como al arrancar).</summary>
    protected void ActuarComo(long? usuarioId) => _usuarioActual.Id = usuarioId;

    private sealed class UsuarioActualFijo : IUsuarioActual
    {
        public long? Id { get; set; }
    }
}
