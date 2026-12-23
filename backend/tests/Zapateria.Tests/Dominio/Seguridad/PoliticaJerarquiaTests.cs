using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Dominio.Seguridad;

public class PoliticaJerarquiaTests
{
    private const long OtroId = 99;

    [Theory]
    [InlineData(TipoRol.Admin, true)]
    [InlineData(TipoRol.Normal, true)]
    [InlineData(TipoRol.Superadmin, false)]
    public void El_superadmin_gestiona_a_admins_y_normales(TipoRol objetivo, bool permitido)
    {
        var resultado = PoliticaJerarquia.PuedeGestionar(Actores.Superadmin(), OtroId, objetivo);

        Assert.Equal(permitido, resultado.EsExito);
    }

    [Theory]
    [InlineData(TipoRol.Normal, true)]
    [InlineData(TipoRol.Admin, false)]
    [InlineData(TipoRol.Superadmin, false)]
    public void Un_admin_solo_gestiona_a_usuarios_normales(TipoRol objetivo, bool permitido)
    {
        var resultado = PoliticaJerarquia.PuedeGestionar(Actores.Admin(), OtroId, objetivo);

        Assert.Equal(permitido, resultado.EsExito);
    }

    [Fact]
    public void Nadie_se_gestiona_a_si_mismo()
    {
        var actor = Actores.Superadmin();

        var resultado = PoliticaJerarquia.PuedeGestionar(actor, actor.UsuarioId, actor.Tipo);

        Assert.Equal(ErroresSeguridad.AccionSobreSiMismo, resultado.Error);
    }

    [Fact]
    public void Cada_quien_puede_editar_sus_propios_datos()
    {
        var actor = Actores.Admin();

        Assert.True(PoliticaJerarquia.PuedeEditarDatos(actor, actor.UsuarioId, actor.Tipo).EsExito);
    }

    [Fact]
    public void Un_admin_no_edita_los_datos_de_otro_admin()
    {
        var resultado = PoliticaJerarquia.PuedeEditarDatos(Actores.Admin(), OtroId, TipoRol.Admin);

        Assert.Equal(ErroresSeguridad.UsuarioFueraDeAlcance, resultado.Error);
    }

    [Fact]
    public void Un_admin_no_ve_a_otros_admins_ni_al_superadmin()
    {
        var actor = Actores.Admin();

        Assert.False(PoliticaJerarquia.PuedeVerUsuario(actor, OtroId, TipoRol.Admin));
        Assert.False(PoliticaJerarquia.PuedeVerUsuario(actor, OtroId, TipoRol.Superadmin));
        Assert.True(PoliticaJerarquia.PuedeVerUsuario(actor, OtroId, TipoRol.Normal));
        Assert.True(PoliticaJerarquia.PuedeVerUsuario(actor, actor.UsuarioId, actor.Tipo));
    }

    [Fact]
    public void Nadie_asigna_el_rol_superadministrador()
    {
        var resultado = PoliticaJerarquia.PuedeAsignarRol(Actores.Superadmin(), Rol.CrearSuperadministrador());

        Assert.Equal(ErroresSeguridad.RolNoAsignable, resultado.Error);
    }

    [Fact]
    public void Solo_el_superadmin_asigna_el_rol_administrador()
    {
        var administrador = Rol.CrearAdministrador();

        Assert.True(PoliticaJerarquia.PuedeAsignarRol(Actores.Superadmin(), administrador).EsExito);
        Assert.Equal(ErroresSeguridad.RolNoAsignable, PoliticaJerarquia.PuedeAsignarRol(Actores.Admin(), administrador).Error);
    }

    [Fact]
    public void Un_admin_asigna_roles_normales()
    {
        Assert.True(PoliticaJerarquia.PuedeAsignarRol(Actores.Admin(), Rol.CrearNormal("Vendedor", null)).EsExito);
    }

    [Fact]
    public void En_la_pestana_roles_un_admin_solo_ve_roles_normales()
    {
        var actor = Actores.Admin();

        Assert.True(PoliticaJerarquia.PuedeVerRol(actor, TipoRol.Normal));
        Assert.False(PoliticaJerarquia.PuedeVerRol(actor, TipoRol.Admin));
        Assert.False(PoliticaJerarquia.PuedeVerRol(actor, TipoRol.Superadmin));
    }
}
