using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

public class AutenticacionApiTests(PostgresFixture postgres) : ApiDePrueba(postgres)
{
    [Fact]
    public async Task Con_datos_correctos_entrega_el_token_el_perfil_y_la_cookie_segura()
    {
        var cliente = NuevoCliente();

        var respuesta = await IniciarSesionAsync(cliente, "  DUENO ", ContrasenaSuperadmin);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var sesion = await LeerAsync<SesionRespuesta>(respuesta);
        Assert.False(string.IsNullOrWhiteSpace(sesion.TokenAcceso));
        Assert.Equal(UsuarioSuperadmin, sesion.Perfil.NombreUsuario);
        Assert.Equal(TipoRol.Superadmin, sesion.Perfil.Rol.Tipo);
        Assert.Equal(Permisos.Todos.Order(), sesion.Perfil.Permisos);

        var cookie = Assert.Single(respuesta.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith($"{CookieRefresco.Nombre}=", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains($"path={CookieRefresco.Ruta}", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task El_token_de_renovacion_no_viaja_en_el_cuerpo()
    {
        var respuesta = await IniciarSesionAsync(NuevoCliente(), UsuarioSuperadmin, ContrasenaSuperadmin);

        var cuerpo = await respuesta.Content.ReadAsStringAsync(CancellationToken);
        Assert.DoesNotContain("refresco", cuerpo, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(UsuarioSuperadmin, "contrasena-equivocada")]
    [InlineData("no-existe", ContrasenaSuperadmin)]
    public async Task Usuario_inexistente_o_contrasena_incorrecta_responden_lo_mismo(string usuario, string contrasena)
    {
        var respuesta = await IniciarSesionAsync(NuevoCliente(), usuario, contrasena);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        var problema = await LeerAsync<Problema>(respuesta);
        Assert.Equal("sesion.credenciales_invalidas", problema.Codigo);
        Assert.Equal("Usuario o contraseña incorrectos.", problema.Detail);
    }

    [Fact]
    public async Task Sin_datos_responde_400_con_el_error_de_cada_campo()
    {
        var respuesta = await IniciarSesionAsync(NuevoCliente(), "", "");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await LeerAsync<Problema>(respuesta);
        Assert.NotNull(problema.Errors);
        Assert.Contains("nombreUsuario", problema.Errors.Keys);
        Assert.Contains("contrasena", problema.Errors.Keys);
    }

    [Fact]
    public async Task Tras_5_intentos_fallidos_bloquea_la_cuenta_15_minutos_aunque_luego_acierte()
    {
        var cliente = NuevoCliente();
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await IniciarSesionAsync(cliente, UsuarioSuperadmin, "mala")).StatusCode);
        }

        var quinto = await IniciarSesionAsync(cliente, UsuarioSuperadmin, "mala");
        var correctaDuranteBloqueo = await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin);

        Assert.Equal(HttpStatusCode.Forbidden, quinto.StatusCode);
        var bloqueo = await LeerAsync<Problema>(quinto);
        Assert.Equal("sesion.cuenta_bloqueada", bloqueo.Codigo);
        Assert.Equal("No tienes acceso.", bloqueo.Detail);
        Assert.Equal(HttpStatusCode.Forbidden, correctaDuranteBloqueo.StatusCode);

        Reloj.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(HttpStatusCode.OK, (await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin)).StatusCode);
    }

    [Fact]
    public async Task Un_usuario_inactivo_no_inicia_sesion()
    {
        await CrearUsuarioAsync("ana", "contrasena-ana", activo: false);

        var respuesta = await IniciarSesionAsync(NuevoCliente(), "ana", "contrasena-ana");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("sesion.cuenta_inactiva", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Un_usuario_con_el_rol_inactivo_no_inicia_sesion()
    {
        await CrearUsuarioAsync("ana", "contrasena-ana", activo: true);
        await ConDbAsync(db => db.Database.ExecuteSqlAsync($"UPDATE roles SET activo = false WHERE nombre = 'Vendedor'", CancellationToken));

        var respuesta = await IniciarSesionAsync(NuevoCliente(), "ana", "contrasena-ana");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("sesion.cuenta_inactiva", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Mi_cuenta_sin_token_responde_401_con_problem_details()
    {
        var respuesta = await NuevoCliente().GetAsync("/api/mi-cuenta", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Mi_cuenta_con_token_devuelve_el_perfil()
    {
        var cliente = await ClienteConSesionAsync();

        var perfil = await cliente.GetFromJsonAsync<Application.Usuarios.Autenticacion.PerfilUsuario>("/api/mi-cuenta", Json, CancellationToken);

        Assert.Equal(UsuarioSuperadmin, perfil!.NombreUsuario);
    }

    [Fact]
    public async Task Si_desactivan_al_usuario_su_token_deja_de_servir()
    {
        await CrearUsuarioAsync("ana", "contrasena-ana", activo: true);
        var cliente = await ClienteConSesionAsync("ana", "contrasena-ana");
        await ConDbAsync(db => db.Database.ExecuteSqlAsync($"UPDATE usuarios SET activo = false WHERE nombre_usuario = 'ana'", CancellationToken));
        OlvidarPermisosEnCache();

        var respuesta = await cliente.GetAsync("/api/mi-cuenta", CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Las_respuestas_llevan_encabezados_de_seguridad()
    {
        var respuesta = await NuevoCliente().GetAsync("/api/salud", CancellationToken);

        Assert.Equal("nosniff", respuesta.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", respuesta.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", respuesta.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", respuesta.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Demasiados_intentos_seguidos_desde_la_misma_ip_responden_429()
    {
        var cliente = NuevoCliente();
        HttpResponseMessage? ultima = null;
        for (var i = 0; i < 11; i++)
        {
            ultima = await IniciarSesionAsync(cliente, "no-existe", "x");
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, ultima!.StatusCode);
    }

    private Task CrearUsuarioAsync(string nombreUsuario, string contrasena, bool activo) =>
        ConDbAsync(async db =>
        {
            var vendedor = await db.Roles.SingleAsync(r => r.Nombre == "Vendedor", CancellationToken);
            var hash = Servicio<IHasherContrasenas>().Calcular(contrasena);
            var usuario = Usuario.Crear("Ana", "López", "55551234", nombreUsuario, hash, vendedor).Valor;
            if (!activo)
            {
                usuario.Desactivar();
            }

            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync(CancellationToken);
        });
}
