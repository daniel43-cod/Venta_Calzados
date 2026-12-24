using System.Net;
using System.Net.Http.Json;
using Zapateria.Api.Seguridad;

namespace Zapateria.Tests.Integracion;

/// <summary>Renovación, cierre de sesión y cambio de contraseña: el ciclo de vida de la cookie de renovación.</summary>
public class SesionApiTests(PostgresFixture postgres) : ApiDePrueba(postgres)
{
    private const string Renovacion = "/api/autenticacion/renovacion";

    [Fact]
    public async Task Renovar_entrega_un_token_nuevo_y_rota_la_cookie()
    {
        var cliente = NuevoCliente();
        var inicio = await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin);
        var cookieInicial = ValorCookie(inicio);

        var renovacion = await cliente.PostAsync(Renovacion, null, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, renovacion.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace((await LeerAsync<SesionRespuesta>(renovacion)).TokenAcceso));
        Assert.NotEqual(cookieInicial, ValorCookie(renovacion));
    }

    [Fact]
    public async Task Sin_cookie_renovar_responde_401()
    {
        var respuesta = await NuevoCliente().PostAsync(Renovacion, null, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("sesion.invalida", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Reusar_una_cookie_ya_rotada_enseguida_solo_la_rechaza()
    {
        var cliente = NuevoCliente();
        var cookieVieja = ValorCookie(await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin));
        await cliente.PostAsync(Renovacion, null, CancellationToken);

        var reuso = await RenovarConCookieAsync(cookieVieja);
        var conLaNueva = await cliente.PostAsync(Renovacion, null, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reuso.StatusCode);
        Assert.Equal(HttpStatusCode.OK, conLaNueva.StatusCode);
    }

    [Fact]
    public async Task Reusar_una_cookie_rotada_hace_rato_cierra_todas_las_sesiones()
    {
        var cliente = NuevoCliente();
        var cookieVieja = ValorCookie(await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin));
        await cliente.PostAsync(Renovacion, null, CancellationToken);
        Reloj.Advance(TimeSpan.FromMinutes(1));

        var reuso = await RenovarConCookieAsync(cookieVieja);
        var conLaNueva = await cliente.PostAsync(Renovacion, null, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, reuso.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, conLaNueva.StatusCode);
    }

    [Fact]
    public async Task Una_cookie_vencida_no_renueva()
    {
        var cliente = NuevoCliente();
        await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin);
        Reloj.Advance(TimeSpan.FromDays(7));

        var respuesta = await cliente.PostAsync(Renovacion, null, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Cerrar_sesion_revoca_la_cookie()
    {
        var cliente = NuevoCliente();
        var cookie = ValorCookie(await IniciarSesionAsync(cliente, UsuarioSuperadmin, ContrasenaSuperadmin));

        var cierre = await cliente.PostAsync("/api/autenticacion/cierre-sesion", null, CancellationToken);
        var renovarDespues = await RenovarConCookieAsync(cookie);

        Assert.Equal(HttpStatusCode.NoContent, cierre.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, renovarDespues.StatusCode);
    }

    [Fact]
    public async Task Cambiar_la_contrasena_sin_sesion_responde_401()
    {
        var respuesta = await CambiarContrasenaAsync(NuevoCliente(), ContrasenaSuperadmin, "nueva-contrasena");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Cambiar_la_contrasena_exige_la_actual()
    {
        var cliente = await ClienteConSesionAsync();

        var respuesta = await CambiarContrasenaAsync(cliente, "no-es-la-actual", "nueva-contrasena");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("sesion.contrasena_actual_incorrecta", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task La_contrasena_nueva_debe_tener_al_menos_8_caracteres()
    {
        var cliente = await ClienteConSesionAsync();

        var respuesta = await CambiarContrasenaAsync(cliente, ContrasenaSuperadmin, "corta");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("contrasenaNueva", (await LeerAsync<Problema>(respuesta)).Errors!.Keys);
    }

    [Fact]
    public async Task Cambiar_la_contrasena_cierra_las_otras_sesiones_y_conserva_la_actual()
    {
        var otroEquipo = NuevoCliente();
        await IniciarSesionAsync(otroEquipo, UsuarioSuperadmin, ContrasenaSuperadmin);
        var esteEquipo = await ClienteConSesionAsync();

        var cambio = await CambiarContrasenaAsync(esteEquipo, ContrasenaSuperadmin, "nueva-contrasena");

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await otroEquipo.PostAsync(Renovacion, null, CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await esteEquipo.PostAsync(Renovacion, null, CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await IniciarSesionAsync(NuevoCliente(), UsuarioSuperadmin, ContrasenaSuperadmin)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await IniciarSesionAsync(NuevoCliente(), UsuarioSuperadmin, "nueva-contrasena")).StatusCode);
    }

    private static Task<HttpResponseMessage> CambiarContrasenaAsync(HttpClient cliente, string actual, string nueva) =>
        cliente.PutAsJsonAsync("/api/autenticacion/contrasena", new { contrasenaActual = actual, contrasenaNueva = nueva }, CancellationToken);

    /// <summary>Simula a alguien que guardó una cookie vieja y la presenta desde otro equipo.</summary>
    private Task<HttpResponseMessage> RenovarConCookieAsync(string valorCookie)
    {
        var cliente = Fabrica.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var peticion = new HttpRequestMessage(HttpMethod.Post, Renovacion);
        peticion.Headers.Add("Cookie", $"{CookieRefresco.Nombre}={valorCookie}");
        return cliente.SendAsync(peticion, CancellationToken);
    }

    private static string ValorCookie(HttpResponseMessage respuesta)
    {
        var cookie = respuesta.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith($"{CookieRefresco.Nombre}=", StringComparison.Ordinal));
        return cookie[(CookieRefresco.Nombre.Length + 1)..cookie.IndexOf(';', StringComparison.Ordinal)];
    }
}
