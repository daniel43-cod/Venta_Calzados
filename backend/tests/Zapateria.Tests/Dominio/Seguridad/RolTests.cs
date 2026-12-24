using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Dominio.Seguridad;

public class RolTests
{
    [Fact]
    public void El_administrador_nace_con_todos_los_permisos()
    {
        var rol = Rol.CrearAdministrador();

        Assert.Equal(Permisos.Todos.ToHashSet(), rol.PermisosEfectivos());
    }

    [Fact]
    public void El_superadministrador_siempre_tiene_todos_los_permisos_aunque_no_tenga_filas()
    {
        var rol = Rol.CrearSuperadministrador();

        Assert.Empty(rol.Permisos);
        Assert.Equal(Permisos.Todos.ToHashSet(), rol.PermisosEfectivos());
    }

    [Fact]
    public void Un_rol_normal_nace_activo_y_sin_permisos()
    {
        var rol = Rol.CrearNormal("  Vendedor  ", "   ");

        Assert.True(rol.Activo);
        Assert.Equal("Vendedor", rol.Nombre);
        Assert.Null(rol.Descripcion);
        Assert.Empty(rol.PermisosEfectivos());
    }

    [Fact]
    public void Los_roles_de_sistema_no_se_renombran()
    {
        var resultado = Rol.CrearAdministrador().ActualizarDatos("Jefe", null);

        Assert.Equal(ErroresSeguridad.RolDeSistemaNoEditable, resultado.Error);
    }

    [Theory]
    [MemberData(nameof(RolesDeSistema))]
    public void Los_roles_de_sistema_no_se_desactivan(Func<Rol> crear)
    {
        var rol = crear();

        var resultado = rol.Desactivar(tieneUsuariosActivos: false);

        Assert.Equal(ErroresSeguridad.RolDeSistemaNoEditable, resultado.Error);
        Assert.True(rol.Activo);
    }

    public static TheoryData<Func<Rol>> RolesDeSistema() =>
        new(Rol.CrearSuperadministrador, Rol.CrearAdministrador);

    [Fact]
    public void Un_rol_con_usuarios_activos_no_se_desactiva()
    {
        var rol = Rol.CrearNormal("Vendedor", null);

        var resultado = rol.Desactivar(tieneUsuariosActivos: true);

        Assert.Equal(ErroresSeguridad.RolConUsuariosActivos, resultado.Error);
        Assert.True(rol.Activo);
    }

    [Fact]
    public void Un_rol_sin_usuarios_activos_se_desactiva_y_se_vuelve_a_activar()
    {
        var rol = Rol.CrearNormal("Vendedor", null);

        Assert.True(rol.Desactivar(tieneUsuariosActivos: false).EsExito);
        Assert.False(rol.Activo);
        Assert.True(rol.Activar().EsExito);
        Assert.True(rol.Activo);
    }

    [Fact]
    public void Nadie_cambia_los_permisos_del_superadministrador()
    {
        var resultado = Rol.CrearSuperadministrador().AsignarPermisos([], Actores.Superadmin());

        Assert.Equal(ErroresSeguridad.PermisosDeSuperadminInmutables, resultado.Error);
    }

    [Fact]
    public void Un_admin_no_cambia_los_permisos_del_rol_administrador()
    {
        var resultado = Rol.CrearAdministrador().AsignarPermisos([Permisos.VentasVer], Actores.Admin());

        Assert.Equal(ErroresSeguridad.SoloSuperadminCambiaPermisosDeAdmin, resultado.Error);
    }

    [Fact]
    public void El_superadmin_puede_quitar_y_devolver_permisos_al_rol_administrador()
    {
        var rol = Rol.CrearAdministrador();
        var sinAnular = Permisos.Todos.Where(p => p != Permisos.VentasAnular).ToList();

        Assert.True(rol.AsignarPermisos(sinAnular, Actores.Superadmin()).EsExito);
        Assert.DoesNotContain(Permisos.VentasAnular, rol.PermisosEfectivos());

        Assert.True(rol.AsignarPermisos(Permisos.Todos, Actores.Superadmin()).EsExito);
        Assert.Contains(Permisos.VentasAnular, rol.PermisosEfectivos());
    }

    [Fact]
    public void Un_admin_asigna_permisos_a_un_rol_normal()
    {
        var rol = Rol.CrearNormal("Vendedor", null);

        var resultado = rol.AsignarPermisos([Permisos.VentasCrear, Permisos.VentasVer], Actores.Admin());

        Assert.True(resultado.EsExito);
        Assert.Equal(new HashSet<string> { Permisos.VentasCrear, Permisos.VentasVer }, rol.PermisosEfectivos());
    }

    [Fact]
    public void Un_usuario_normal_no_gestiona_roles_normales()
    {
        var rol = Rol.CrearNormal("Vendedor", null);

        var resultado = rol.AsignarPermisos([Permisos.VentasVer], Actores.Normal(Permisos.VentasVer));

        Assert.Equal(ErroresSeguridad.RolFueraDeAlcance, resultado.Error);
    }

    [Theory]
    [InlineData(Permisos.UsuariosGestionar)]
    [InlineData(Permisos.RolesGestionar)]
    public void Un_rol_normal_no_recibe_permisos_exclusivos_de_administracion(string permiso)
    {
        var rol = Rol.CrearNormal("Encargado", null);

        var resultado = rol.AsignarPermisos([Permisos.VentasVer, permiso], Actores.Superadmin());

        Assert.Equal(ErroresSeguridad.PermisoExclusivoDeAdministracion, resultado.Error);
        Assert.Empty(rol.Permisos);
    }

    [Fact]
    public void Un_permiso_que_no_esta_en_el_catalogo_se_rechaza()
    {
        var resultado = Rol.CrearNormal("Vendedor", null).AsignarPermisos(["ventas.borrar"], Actores.Admin());

        Assert.Equal(TipoError.Validacion, resultado.Error?.Tipo);
        Assert.Equal("rol.permiso_inexistente", resultado.Error?.Codigo);
    }

    [Fact]
    public void Un_admin_no_da_un_permiso_que_no_tiene()
    {
        var rol = Rol.CrearNormal("Vendedor", null);

        var resultado = rol.AsignarPermisos([Permisos.VentasAnular], Actores.Admin(sinEstos: Permisos.VentasAnular));

        Assert.Equal(ErroresSeguridad.PermisoNoPropio, resultado.Error);
    }

    [Fact]
    public void Un_admin_no_quita_un_permiso_que_no_tiene_pero_conserva_el_resto()
    {
        var rol = Rol.CrearNormal("Vendedor", null);
        rol.AsignarPermisos([Permisos.VentasAnular, Permisos.VentasVer], Actores.Superadmin());
        var adminSinAnular = Actores.Admin(sinEstos: Permisos.VentasAnular);

        var quitar = rol.AsignarPermisos([Permisos.VentasVer], adminSinAnular);
        var agregarOtro = rol.AsignarPermisos([Permisos.VentasAnular, Permisos.VentasVer, Permisos.VentasCrear], adminSinAnular);

        Assert.Equal(ErroresSeguridad.PermisoNoPropio, quitar.Error);
        Assert.True(agregarOtro.EsExito);
        Assert.Contains(Permisos.VentasAnular, rol.PermisosEfectivos());
    }

    [Fact]
    public void Un_permiso_nuevo_del_catalogo_solo_se_agrega_al_rol_administrador()
    {
        var admin = Rol.CrearAdministrador();
        admin.AsignarPermisos(Permisos.Todos.Where(p => p != Permisos.OfertasGestionar), Actores.Superadmin());
        var normal = Rol.CrearNormal("Vendedor", null);

        admin.AgregarPermisoNuevoDelCatalogo(Permisos.OfertasGestionar);
        normal.AgregarPermisoNuevoDelCatalogo(Permisos.OfertasGestionar);

        Assert.Contains(Permisos.OfertasGestionar, admin.PermisosEfectivos());
        Assert.Empty(normal.Permisos);
    }
}
