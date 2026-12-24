using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Zapateria.Api.Comandos;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Recuperacion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

/// <summary>Comando de servidor restablecer-superadmin, contra una base real.</summary>
public class RestablecerSuperadminTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    private const string ContrasenaNueva = "nueva-contrasena-segura";

    private sealed class LectorFijo(params string?[] respuestas) : ILectorContrasena
    {
        private readonly Queue<string?> _respuestas = new(respuestas);

        public string? Leer(string mensaje) => _respuestas.Count > 0 ? _respuestas.Dequeue() : null;
    }

    private async Task<(int Codigo, string Salida)> EjecutarAsync(params string?[] respuestas)
    {
        await using var alcance = Servicios.CreateAsyncScope();
        var salida = new StringWriter();
        var comando = new ComandoRestablecerSuperadmin(
            alcance.ServiceProvider.GetRequiredService<RestablecerSuperadmin>(), new LectorFijo(respuestas), salida);
        var codigo = await comando.EjecutarAsync(CancellationToken);
        return (codigo, salida.ToString());
    }

    private Task<Usuario> SuperadminAsync() =>
        ConDbAsync(db => db.Usuarios.AsNoTracking().SingleAsync(u => u.Rol.Tipo == TipoRol.Superadmin, CancellationToken));

    private VerificacionContrasena Verificar(Usuario usuario, string contrasena) =>
        Servicio<IHasherContrasenas>().Verificar(usuario.PasswordHash, contrasena);

    [Fact]
    public async Task Cambia_la_contrasena_y_la_anterior_deja_de_servir()
    {
        await InicializarAsync();

        var (codigo, salida) = await EjecutarAsync(ContrasenaNueva, ContrasenaNueva);

        var superadmin = await SuperadminAsync();
        Assert.Equal(ComandoRestablecerSuperadmin.CodigoExito, codigo);
        Assert.NotEqual(VerificacionContrasena.Incorrecta, Verificar(superadmin, ContrasenaNueva));
        Assert.Equal(VerificacionContrasena.Incorrecta, Verificar(superadmin, ContrasenaSuperadmin));
        Assert.DoesNotContain(ContrasenaNueva, salida);
    }

    [Fact]
    public async Task Quita_el_bloqueo_por_intentos_fallidos()
    {
        await InicializarAsync();
        await ConDbAsync(async db =>
        {
            var superadmin = await db.Usuarios.SingleAsync(u => u.Rol.Tipo == TipoRol.Superadmin, CancellationToken);
            var politica = new PoliticaBloqueo(1, TimeSpan.FromHours(1));
            superadmin.RegistrarIntentoFallido(DateTime.UtcNow, politica);
            await db.SaveChangesAsync(CancellationToken);
        });

        await EjecutarAsync(ContrasenaNueva, ContrasenaNueva);

        var desbloqueado = await SuperadminAsync();
        Assert.Null(desbloqueado.BloqueadoHasta);
        Assert.Equal(0, desbloqueado.IntentosFallidos);
    }

    [Fact]
    public async Task Cierra_todas_sus_sesiones()
    {
        await InicializarAsync();
        var id = (await SuperadminAsync()).Id;
        await ConDbAsync(async db =>
        {
            db.TokensRefresco.Add(TokenRefresco.Emitir(id, new string('a', 64), DateTime.UtcNow, TimeSpan.FromDays(7)));
            db.TokensRefresco.Add(TokenRefresco.Emitir(id, new string('b', 64), DateTime.UtcNow, TimeSpan.FromDays(7)));
            await db.SaveChangesAsync(CancellationToken);
        });

        await EjecutarAsync(ContrasenaNueva, ContrasenaNueva);

        var abiertas = await ConDbAsync(db => db.TokensRefresco.CountAsync(t => t.UsuarioId == id && t.RevocadoEn == null, CancellationToken));
        Assert.Equal(0, abiertas);
    }

    [Fact]
    public async Task Si_no_coinciden_no_cambia_nada()
    {
        await InicializarAsync();

        var (codigo, salida) = await EjecutarAsync(ContrasenaNueva, "otra-contrasena-distinta");

        Assert.Equal(ComandoRestablecerSuperadmin.CodigoError, codigo);
        Assert.Contains("no coinciden", salida);
        Assert.NotEqual(VerificacionContrasena.Incorrecta, Verificar(await SuperadminAsync(), ContrasenaSuperadmin));
    }

    [Fact]
    public async Task Rechaza_una_contrasena_corta()
    {
        await InicializarAsync();

        var (codigo, salida) = await EjecutarAsync("corta", "corta");

        Assert.Equal(ComandoRestablecerSuperadmin.CodigoError, codigo);
        Assert.Contains("al menos 8", salida);
        Assert.NotEqual(VerificacionContrasena.Incorrecta, Verificar(await SuperadminAsync(), ContrasenaSuperadmin));
    }

    [Fact]
    public async Task Si_la_entrada_termina_se_cancela()
    {
        await InicializarAsync();

        var (codigo, _) = await EjecutarAsync(ContrasenaNueva);

        Assert.Equal(ComandoRestablecerSuperadmin.CodigoError, codigo);
    }

    [Fact]
    public async Task Sin_superadmin_avisa_que_hay_que_arrancar_la_api()
    {
        var (codigo, salida) = await EjecutarAsync(ContrasenaNueva, ContrasenaNueva);

        Assert.Equal(ComandoRestablecerSuperadmin.CodigoError, codigo);
        Assert.Contains("No hay superadministrador", salida);
    }

    [Theory]
    [InlineData(new[] { "restablecer-superadmin" }, true)]
    [InlineData(new string[0], false)]
    [InlineData(new[] { "otro-comando" }, false)]
    [InlineData(new[] { "Restablecer-Superadmin" }, false)]
    public void Reconoce_el_comando_solo_por_su_nombre_exacto(string[] args, bool esperado) =>
        Assert.Equal(esperado, ComandoRestablecerSuperadmin.SePidio(args));
}
