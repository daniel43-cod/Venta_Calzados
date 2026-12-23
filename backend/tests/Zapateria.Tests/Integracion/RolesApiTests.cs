using System.Net;
using System.Net.Http.Json;
using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Application.Usuarios.Roles;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

/// <summary>Roles y permisos por la API: alcance, permisos exclusivos, estado y efecto inmediato.</summary>
public class RolesApiTests(PostgresFixture postgres) : GestionApiDePrueba(postgres)
{
    private static Task<HttpResponseMessage> CrearRolAsync(HttpClient cliente, string nombre, params string[] permisos) =>
        cliente.PostAsJsonAsync("/api/roles", new SolicitudRol(nombre, null, permisos), Json, CancellationToken);

    /// <summary>Del rol Administrador solo cambian los permisos: se reenvían su nombre y descripción tal cual.</summary>
    private static async Task<HttpResponseMessage> CambiarPermisosDelAdministradorAsync(HttpClient superadmin, string[] permisos)
    {
        var roles = await superadmin.GetFromJsonAsync<Pagina<RolResumen>>("/api/roles", Json, CancellationToken);
        var administrador = roles!.Elementos.Single(r => r.Id == IdRolAdministrador);
        return await superadmin.PutAsJsonAsync(
            $"/api/roles/{IdRolAdministrador}",
            new SolicitudRol(administrador.Nombre, administrador.Descripcion, permisos),
            Json,
            CancellationToken);
    }

    [Fact]
    public async Task Se_crea_un_rol_con_permisos()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearRolAsync(dueno, "Cajero", Permisos.VentasCrear, Permisos.VentasVer);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var rol = await LeerAsync<RolResumen>(respuesta);
        Assert.Equal(TipoRol.Normal, rol.Tipo);
        Assert.Equal([Permisos.VentasCrear, Permisos.VentasVer], rol.Permisos.Order());
    }

    [Fact]
    public async Task El_nombre_del_rol_es_unico_sin_distinguir_mayusculas()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearRolAsync(dueno, "vendedor");

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("rol.nombre_en_uso", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Theory]
    [InlineData(Permisos.UsuariosGestionar)]
    [InlineData(Permisos.RolesGestionar)]
    public async Task Un_rol_normal_no_recibe_permisos_de_administracion(string permiso)
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearRolAsync(dueno, "Encargado", permiso);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("rol.permiso_exclusivo_admin", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Un_permiso_inexistente_se_rechaza()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearRolAsync(dueno, "Raro", "permiso.inventado");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Solo_el_superadmin_ve_el_rol_Administrador()
    {
        var dueno = await ClienteConSesionAsync();
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");

        var deDueno = await dueno.GetFromJsonAsync<Pagina<RolResumen>>("/api/roles", Json, CancellationToken);
        var deAdmin = await admin.GetFromJsonAsync<Pagina<RolResumen>>("/api/roles", Json, CancellationToken);

        Assert.Equal(IdRolAdministrador, deDueno!.Elementos[0].Id);
        Assert.DoesNotContain(deDueno.Elementos, r => r.Tipo == TipoRol.Superadmin);
        Assert.All(deAdmin!.Elementos, r => Assert.Equal(TipoRol.Normal, r.Tipo));
    }

    [Fact]
    public async Task Un_admin_no_da_permisos_que_no_tiene()
    {
        var dueno = await ClienteConSesionAsync();
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");
        var sinReportes = Permisos.Todos.Where(p => p != Permisos.ReportesVer).ToArray();
        (await CambiarPermisosDelAdministradorAsync(dueno, sinReportes)).EnsureSuccessStatusCode();

        var respuesta = await CrearRolAsync(admin, "Contador", Permisos.ReportesVer);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
        Assert.Equal("rol.permiso_no_propio", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Quitar_un_permiso_al_rol_Administrador_tiene_efecto_inmediato()
    {
        var dueno = await ClienteConSesionAsync();
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/permisos", CancellationToken)).StatusCode);
        var sinRoles = Permisos.Todos.Where(p => p != Permisos.RolesGestionar).ToArray();

        var cambio = await CambiarPermisosDelAdministradorAsync(dueno, sinRoles);

        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync("/api/permisos", CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task Un_admin_no_cambia_los_permisos_del_rol_Administrador()
    {
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");

        var respuesta = await admin.PutAsJsonAsync(
            $"/api/roles/{IdRolAdministrador}", new SolicitudRol("Administrador", null, []), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_rol_con_usuarios_activos_no_se_desactiva()
    {
        var dueno = await ClienteConSesionAsync();
        await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var respuesta = await dueno.PutAsJsonAsync(
            $"/api/roles/{await RolIdAsync(dueno, "Vendedor")}/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("rol.con_usuarios_activos", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Un_rol_inactivo_no_se_asigna_a_usuarios_nuevos()
    {
        var dueno = await ClienteConSesionAsync();
        var rol = await LeerAsync<RolResumen>(await CrearRolAsync(dueno, "Temporal", Permisos.VentasVer));
        (await dueno.PutAsJsonAsync($"/api/roles/{rol.Id}/estado", new SolicitudEstado(false), Json, CancellationToken))
            .EnsureSuccessStatusCode();

        var respuesta = await CrearUsuarioAsync(dueno, "temporal1", rol.Id);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("rol.inactivo", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task El_catalogo_de_permisos_viene_agrupado_por_modulo()
    {
        var dueno = await ClienteConSesionAsync();

        var modulos = (await dueno.GetFromJsonAsync<List<ModuloDePermisos>>("/api/permisos", Json, CancellationToken))!;

        Assert.Equal(Permisos.Todos.Count, modulos.Sum(m => m.Permisos.Count));
        Assert.Contains(modulos, m => m.Modulo == ModulosPermiso.Seguridad);
    }
}
