using System.Net.Http.Json;
using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Application.Usuarios.Roles;

namespace Zapateria.Tests.Integracion;

/// <summary>Ayudas comunes para las pruebas de usuarios y roles.</summary>
public abstract class GestionApiDePrueba(PostgresFixture postgres) : ApiDePrueba(postgres)
{
    public const string ContrasenaInicial = "contrasena-inicial";

    /// <summary>Id fijo del rol Administrador, sembrado por la migración inicial.</summary>
    protected const long IdRolAdministrador = 2;

    private int _telefonos;

    /// <summary>Un teléfono de 8 dígitos distinto en cada llamada.</summary>
    protected string NuevoTelefono() => $"4000{Interlocked.Increment(ref _telefonos):D4}";

    protected static async Task<long> RolIdAsync(HttpClient cliente, string nombre)
    {
        var roles = await cliente.GetFromJsonAsync<Pagina<RolResumen>>(
            $"/api/roles?busqueda={Uri.EscapeDataString(nombre)}", Json, CancellationToken);
        return roles!.Elementos.Single(r => r.Nombre == nombre).Id;
    }

    protected Task<HttpResponseMessage> CrearUsuarioAsync(HttpClient cliente, string nombreUsuario, long rolId, string? telefono = null) =>
        cliente.PostAsJsonAsync(
            "/api/usuarios",
            new SolicitudCrearUsuario("Prueba", "Ceniza", telefono ?? NuevoTelefono(), nombreUsuario, ContrasenaInicial, rolId),
            Json,
            CancellationToken);

    /// <summary>Crea (como superadmin) un usuario del rol indicado y devuelve un cliente con su sesión iniciada.</summary>
    protected async Task<(HttpClient Cliente, UsuarioResumen Usuario)> UsuarioConSesionAsync(string nombreUsuario, string rol)
    {
        var dueno = await ClienteConSesionAsync();
        var respuesta = await CrearUsuarioAsync(dueno, nombreUsuario, await RolIdAsync(dueno, rol));
        respuesta.EnsureSuccessStatusCode();
        var usuario = await LeerAsync<UsuarioResumen>(respuesta);
        return (await ClienteConSesionAsync(nombreUsuario, ContrasenaInicial), usuario);
    }
}
