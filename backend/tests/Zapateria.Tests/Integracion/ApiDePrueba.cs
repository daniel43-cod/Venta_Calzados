using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using Zapateria.Application;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Infrastructure;
using Zapateria.Infrastructure.Persistence;

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Levanta la API completa en memoria (WebApplicationFactory) contra una base PostgreSQL nueva y migrada.
/// El reloj es falso: las pruebas lo adelantan para simular el paso del tiempo.
/// </summary>
public abstract class ApiDePrueba(PostgresFixture postgres) : IAsyncLifetime
{
    public const string UsuarioSuperadmin = "dueno";
    public const string ContrasenaSuperadmin = "contrasena-de-prueba";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private WebApplicationFactory<Program>? _fabrica;

    protected FakeTimeProvider Reloj { get; } = new(DateTimeOffset.UtcNow);

    protected WebApplicationFactory<Program> Fabrica => _fabrica ?? throw new InvalidOperationException("La prueba no se inicializó.");

    protected static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        var configuracion = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Zapateria"] = postgres.CadenaDeConexion($"prueba_{Guid.NewGuid():N}"),
            ["Superadmin:Nombre"] = "Dueño",
            ["Superadmin:Apellido"] = "Ceniza",
            ["Superadmin:Telefono"] = "55550000",
            ["Superadmin:Usuario"] = UsuarioSuperadmin,
            ["Superadmin:Contrasena"] = ContrasenaSuperadmin,
            ["Jwt:ClaveFirma"] = "clave-de-prueba-solo-para-las-pruebas-automaticas-0123456789",
            // Cada prueba revisa cuando lo necesita; el proceso nocturno no debe tocar su base al arrancar.
            ["RevisionInventario:Activa"] = "false",
        };
        foreach (var (clave, valor) in ConfiguracionAlmacenamiento())
        {
            configuracion[clave] = valor;
        }

        await MigrarAsync(configuracion);

        _fabrica = new WebApplicationFactory<Program>().WithWebHostBuilder(web =>
        {
            web.UseEnvironment("Pruebas");

            // UseSetting (y no ConfigureAppConfiguration): Program lee la configuración mientras registra servicios.
            foreach (var (clave, valor) in configuracion)
            {
                web.UseSetting(clave, valor);
            }

            web.ConfigureServices(servicios =>
            {
                servicios.RemoveAll<TimeProvider>();
                servicios.AddSingleton<TimeProvider>(Reloj);
            });
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_fabrica is null)
        {
            return;
        }

        await using (var alcance = _fabrica.Services.CreateAsyncScope())
        {
            await alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>().Database.EnsureDeletedAsync(CancellationToken.None);
        }

        await _fabrica.DisposeAsync();
    }

    /// <summary>Cliente que guarda cookies. Usa https para que el navegador simulado acepte la cookie Secure.</summary>
    protected HttpClient NuevoCliente() =>
        Fabrica.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    protected static Task<HttpResponseMessage> IniciarSesionAsync(HttpClient cliente, string usuario, string contrasena) =>
        cliente.PostAsJsonAsync("/api/autenticacion/inicio-sesion", new { nombreUsuario = usuario, contrasena }, CancellationToken);

    /// <summary>Inicia sesión como superadmin y deja el token de acceso puesto en el cliente.</summary>
    protected async Task<HttpClient> ClienteConSesionAsync(string usuario = UsuarioSuperadmin, string contrasena = ContrasenaSuperadmin)
    {
        var cliente = NuevoCliente();
        var respuesta = await IniciarSesionAsync(cliente, usuario, contrasena);
        respuesta.EnsureSuccessStatusCode();
        var sesion = await LeerAsync<SesionRespuesta>(respuesta);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.TokenAcceso);
        return cliente;
    }

    protected static async Task<T> LeerAsync<T>(HttpResponseMessage respuesta) =>
        (await respuesta.Content.ReadFromJsonAsync<T>(Json, CancellationToken))!;

    protected async Task<T> ConDbAsync<T>(Func<ZapateriaDbContext, Task<T>> accion)
    {
        await using var alcance = Fabrica.Services.CreateAsyncScope();
        return await accion(alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>());
    }

    protected Task ConDbAsync(Func<ZapateriaDbContext, Task> accion) =>
        ConDbAsync(async db =>
        {
            await accion(db);
            return true;
        });

    /// <summary>Como lo hará la API al cambiar usuarios o roles: olvida los permisos recordados.</summary>
    protected void OlvidarPermisosEnCache() => Fabrica.Services.GetRequiredService<CacheActores>().InvalidarTodo();

    protected T Servicio<T>() where T : notnull => Fabrica.Services.GetRequiredService<T>();

    /// <summary>Las pruebas que suben fotos la cambian por un bucket propio en RustFS.</summary>
    protected virtual Dictionary<string, string?> ConfiguracionAlmacenamiento() => RustfsFixture.ConfiguracionSinUso();

    private static async Task MigrarAsync(Dictionary<string, string?> configuracion)
    {
        var servicios = new ServiceCollection().AddLogging().AddSingleton<IUsuarioActual, SinUsuario>();
        servicios.AddApplication();
        servicios.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(configuracion).Build());
        await using var proveedor = servicios.BuildServiceProvider();
        await using var alcance = proveedor.CreateAsyncScope();
        await alcance.ServiceProvider.GetRequiredService<ZapateriaDbContext>().Database.MigrateAsync(CancellationToken);
    }

    private sealed class SinUsuario : IUsuarioActual
    {
        public long? Id => null;
    }

    protected sealed record SesionRespuesta(string TokenAcceso, DateTime ExpiraEn, PerfilUsuario Perfil);

    protected sealed record Problema(int Status, string? Title, string? Detail, string? Codigo, Dictionary<string, string[]>? Errors);
}
