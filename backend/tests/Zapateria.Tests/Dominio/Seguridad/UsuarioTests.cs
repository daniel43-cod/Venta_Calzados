using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Dominio.Seguridad;

public class UsuarioTests
{
    private static readonly DateTime Ahora = new(2026, 12, 23, 15, 0, 0, DateTimeKind.Utc);
    private static readonly PoliticaBloqueo Bloqueo = new(IntentosMaximos: 5, Duracion: TimeSpan.FromMinutes(15));

    private static Usuario CrearUsuario(Rol? rol = null) =>
        Usuario.Crear(" Ana ", " López ", "55551234", "  Ana.Lopez ", "hash", rol ?? Rol.CrearNormal("Vendedor", null)).Valor;

    [Fact]
    public void Al_crear_limpia_espacios_y_guarda_el_nombre_de_usuario_en_minusculas()
    {
        var usuario = CrearUsuario();

        Assert.Equal("Ana", usuario.Nombre);
        Assert.Equal("López", usuario.Apellido);
        Assert.Equal("ana.lopez", usuario.NombreUsuario);
        Assert.True(usuario.Activo);
    }

    [Fact]
    public void No_se_crea_un_usuario_con_un_rol_inactivo()
    {
        var rol = Rol.CrearNormal("Vendedor", null);
        rol.Desactivar(tieneUsuariosActivos: false);

        var resultado = Usuario.Crear("Ana", "López", "55551234", "ana", "hash", rol);

        Assert.Equal(ErroresSeguridad.RolInactivo, resultado.Error);
    }

    [Fact]
    public void No_se_cambia_a_un_rol_inactivo()
    {
        var usuario = CrearUsuario();
        var inactivo = Rol.CrearNormal("Bodeguero", null);
        inactivo.Desactivar(tieneUsuariosActivos: false);

        var resultado = usuario.CambiarRol(inactivo);

        Assert.Equal(ErroresSeguridad.RolInactivo, resultado.Error);
        Assert.Equal("Vendedor", usuario.Rol.Nombre);
    }

    [Fact]
    public void Un_usuario_inactivo_no_puede_iniciar_sesion()
    {
        var usuario = CrearUsuario();

        usuario.Desactivar();

        Assert.False(usuario.PuedeIniciarSesion());
    }

    [Fact]
    public void Un_usuario_con_el_rol_inactivo_no_puede_iniciar_sesion()
    {
        var rol = Rol.CrearNormal("Vendedor", null);
        var usuario = CrearUsuario(rol);

        rol.Desactivar(tieneUsuariosActivos: false);

        Assert.False(usuario.PuedeIniciarSesion());
    }

    [Fact]
    public void Se_bloquea_al_llegar_al_maximo_de_intentos_fallidos()
    {
        var usuario = CrearUsuario();

        for (var i = 0; i < Bloqueo.IntentosMaximos - 1; i++)
        {
            usuario.RegistrarIntentoFallido(Ahora, Bloqueo);
        }

        Assert.False(usuario.EstaBloqueado(Ahora));

        usuario.RegistrarIntentoFallido(Ahora, Bloqueo);

        Assert.True(usuario.EstaBloqueado(Ahora));
        Assert.True(usuario.EstaBloqueado(Ahora + Bloqueo.Duracion - TimeSpan.FromSeconds(1)));
        Assert.False(usuario.EstaBloqueado(Ahora + Bloqueo.Duracion));
    }

    [Fact]
    public void Un_ingreso_exitoso_reinicia_los_intentos()
    {
        var usuario = CrearUsuario();
        usuario.RegistrarIntentoFallido(Ahora, Bloqueo);

        usuario.RegistrarIngresoExitoso();

        Assert.Equal(0, usuario.IntentosFallidos);
    }

    [Fact]
    public void Una_contrasena_nueva_quita_el_bloqueo()
    {
        var usuario = CrearUsuario();
        for (var i = 0; i < Bloqueo.IntentosMaximos; i++)
        {
            usuario.RegistrarIntentoFallido(Ahora, Bloqueo);
        }

        usuario.EstablecerPasswordHash("otro-hash");

        Assert.False(usuario.EstaBloqueado(Ahora));
        Assert.Equal("otro-hash", usuario.PasswordHash);
    }
}
