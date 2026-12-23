using System.Net;
using System.Net.Http.Json;
using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

/// <summary>Gestión de usuarios por la API: jerarquía, unicidad, estado y contraseñas.</summary>
public class UsuariosApiTests(PostgresFixture postgres) : GestionApiDePrueba(postgres)
{
    [Fact]
    public async Task El_superadmin_crea_un_usuario_que_puede_iniciar_sesion()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearUsuarioAsync(dueno, "  Ana.Lopez ", await RolIdAsync(dueno, "Vendedor"));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creado = await LeerAsync<UsuarioResumen>(respuesta);
        Assert.Equal("ana.lopez", creado.NombreUsuario);
        Assert.Equal($"/api/usuarios/{creado.Id}", respuesta.Headers.Location!.AbsolutePath);
        Assert.Equal(HttpStatusCode.OK, (await IniciarSesionAsync(NuevoCliente(), "ANA.LOPEZ", ContrasenaInicial)).StatusCode);
    }

    [Fact]
    public async Task Un_vendedor_no_puede_gestionar_usuarios()
    {
        var (vendedor, _) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var respuesta = await vendedor.GetAsync("/api/usuarios", CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_admin_no_puede_crear_administradores()
    {
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");

        var asignables = await admin.GetFromJsonAsync<List<RolAsignable>>("/api/usuarios/roles-asignables", Json, CancellationToken);
        var respuesta = await CrearUsuarioAsync(admin, "admin2", IdRolAdministrador);

        Assert.DoesNotContain(asignables!, r => r.Id == IdRolAdministrador);
        Assert.Contains(asignables!, r => r.Nombre == "Vendedor");
        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("usuario.rol_no_asignable", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Un_admin_no_ve_al_superadmin_ni_a_otros_admins()
    {
        var (admin, yo) = await UsuarioConSesionAsync("admin1", "Administrador");
        var (_, otroAdmin) = await UsuarioConSesionAsync("admin2", "Administrador");
        var (_, vendedor) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var lista = await admin.GetFromJsonAsync<Pagina<UsuarioResumen>>("/api/usuarios", Json, CancellationToken);
        var superadmin = await admin.GetAsync("/api/usuarios/1", CancellationToken);
        var otro = await admin.GetAsync($"/api/usuarios/{otroAdmin.Id}", CancellationToken);

        Assert.Equal([yo.Id, vendedor.Id], lista!.Elementos.Select(u => u.Id).Order());
        Assert.False(lista.Elementos.Single(u => u.Id == yo.Id).PuedeGestionar);
        Assert.Equal(HttpStatusCode.NotFound, superadmin.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, otro.StatusCode);
    }

    [Fact]
    public async Task El_nombre_de_usuario_es_unico_sin_distinguir_mayusculas()
    {
        var dueno = await ClienteConSesionAsync();
        var vendedor = await RolIdAsync(dueno, "Vendedor");
        await CrearUsuarioAsync(dueno, "ana", vendedor);

        var respuesta = await CrearUsuarioAsync(dueno, "ANA", vendedor);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("usuario.nombre_usuario_en_uso", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task El_telefono_es_unico_entre_usuarios()
    {
        var dueno = await ClienteConSesionAsync();
        var vendedor = await RolIdAsync(dueno, "Vendedor");
        await CrearUsuarioAsync(dueno, "ana", vendedor, telefono: "41112222");

        var respuesta = await CrearUsuarioAsync(dueno, "beto", vendedor, telefono: "41112222");

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("usuario.telefono_en_uso", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Theory]
    [InlineData("4111-222")]
    [InlineData("4111222")]
    [InlineData("4111 2222")]
    public async Task Un_telefono_que_no_son_8_digitos_se_rechaza(string telefono)
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearUsuarioAsync(dueno, "ana", await RolIdAsync(dueno, "Vendedor"), telefono);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("telefono", (await LeerAsync<Problema>(respuesta)).Errors!.Keys);
    }

    [Fact]
    public async Task Nadie_se_desactiva_a_si_mismo()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await dueno.PutAsJsonAsync("/api/usuarios/1/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("usuario.accion_sobre_si_mismo", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Uno_mismo_edita_sus_datos_pero_no_su_rol_ni_su_usuario()
    {
        var (admin, yo) = await UsuarioConSesionAsync("admin1", "Administrador");

        var datos = await admin.PutAsJsonAsync(
            $"/api/usuarios/{yo.Id}",
            new SolicitudActualizarUsuario("Nuevo", "Nombre", "42223333", yo.NombreUsuario, yo.Rol.Id),
            Json, CancellationToken);
        var usuario = await admin.PutAsJsonAsync(
            $"/api/usuarios/{yo.Id}",
            new SolicitudActualizarUsuario("Nuevo", "Nombre", "42223333", "otro.nombre", yo.Rol.Id),
            Json, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, datos.StatusCode);
        Assert.Equal("Nuevo", (await LeerAsync<UsuarioResumen>(datos)).Nombre);
        Assert.Equal(HttpStatusCode.Forbidden, usuario.StatusCode);
    }

    [Fact]
    public async Task Desactivar_un_usuario_le_impide_entrar_y_corta_su_sesion()
    {
        var dueno = await ClienteConSesionAsync();
        var (vendedor, usuario) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var respuesta = await dueno.PutAsJsonAsync($"/api/usuarios/{usuario.Id}/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.False((await LeerAsync<UsuarioResumen>(respuesta)).Activo);
        Assert.Equal(HttpStatusCode.Forbidden, (await vendedor.GetAsync("/api/mi-cuenta", CancellationToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await vendedor.PostAsync("/api/autenticacion/renovacion", null, CancellationToken)).StatusCode);
        var inicio = await IniciarSesionAsync(NuevoCliente(), "vendedor1", ContrasenaInicial);
        Assert.Equal(HttpStatusCode.Forbidden, inicio.StatusCode);
        Assert.Equal("sesion.cuenta_inactiva", (await LeerAsync<Problema>(inicio)).Codigo);
    }

    [Fact]
    public async Task Restablecer_la_contrasena_reemplaza_la_anterior()
    {
        var dueno = await ClienteConSesionAsync();
        var (_, usuario) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var respuesta = await dueno.PutAsJsonAsync(
            $"/api/usuarios/{usuario.Id}/contrasena", new SolicitudRestablecerContrasena("otra-contrasena"), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await IniciarSesionAsync(NuevoCliente(), "vendedor1", ContrasenaInicial)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await IniciarSesionAsync(NuevoCliente(), "vendedor1", "otra-contrasena")).StatusCode);
    }

    [Fact]
    public async Task Un_admin_no_restablece_la_contrasena_del_superadmin()
    {
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");

        var respuesta = await admin.PutAsJsonAsync(
            "/api/usuarios/1/contrasena", new SolicitudRestablecerContrasena("otra-contrasena"), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task La_busqueda_filtra_y_pagina()
    {
        var dueno = await ClienteConSesionAsync();
        var vendedor = await RolIdAsync(dueno, "Vendedor");
        foreach (var nombre in new[] { "carlos1", "carlos2", "carlos3", "diana" })
        {
            await CrearUsuarioAsync(dueno, nombre, vendedor);
        }

        var pagina = await dueno.GetFromJsonAsync<Pagina<UsuarioResumen>>(
            "/api/usuarios?busqueda=CARLOS&tamanoPagina=2&pagina=2", Json, CancellationToken);

        Assert.Equal(3, pagina!.Total);
        Assert.Equal(2, pagina.TotalPaginas);
        Assert.Single(pagina.Elementos);
    }
}
