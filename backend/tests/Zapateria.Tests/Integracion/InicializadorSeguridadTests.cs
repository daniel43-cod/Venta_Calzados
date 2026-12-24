using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

public class InicializadorSeguridadTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    private static readonly ActorSeguridad Superadmin = new(1, TipoRol.Superadmin, Permisos.Todos.ToHashSet());

    [Fact]
    public async Task La_primera_vez_copia_el_catalogo_y_da_todo_al_administrador()
    {
        await InicializarAsync();

        var (permisos, administrador) = await ConDbAsync(async db => (
            await db.Permisos.Select(p => p.Codigo).ToListAsync(CancellationToken),
            await db.Roles.Include(r => r.Permisos).SingleAsync(r => r.Tipo == TipoRol.Admin, CancellationToken)));

        Assert.Equal(Permisos.Todos.Order(), permisos.Order());
        Assert.Equal(Permisos.Todos.ToHashSet(), administrador.PermisosEfectivos());
    }

    [Fact]
    public async Task La_primera_vez_crea_el_superadmin_con_la_contrasena_en_hash()
    {
        await InicializarAsync();

        var superadmin = await ConDbAsync(db => db.Usuarios.Include(u => u.Rol)
            .SingleAsync(u => u.Rol.Tipo == TipoRol.Superadmin, CancellationToken));

        Assert.Equal("dueno.ceniza", superadmin.NombreUsuario);
        Assert.NotEqual(ContrasenaSuperadmin, superadmin.PasswordHash);
        Assert.Equal(VerificacionContrasena.Correcta,
            Servicio<IHasherContrasenas>().Verificar(superadmin.PasswordHash, ContrasenaSuperadmin));
        Assert.NotEqual(default, superadmin.CreadoEn);
    }

    [Fact]
    public async Task La_primera_vez_crea_los_roles_vendedor_y_bodeguero()
    {
        await InicializarAsync();

        var roles = await ConDbAsync(db => db.Roles.Include(r => r.Permisos)
            .Where(r => r.Tipo == TipoRol.Normal)
            .ToDictionaryAsync(r => r.Nombre, r => r.PermisosEfectivos(), CancellationToken));

        Assert.Equal(RolesIniciales.Todos.Count, roles.Count);
        Assert.All(RolesIniciales.Todos, inicial => Assert.Equal(inicial.Permisos.ToHashSet(), roles[inicial.Nombre]));
    }

    [Fact]
    public async Task Ejecutarla_otra_vez_no_duplica_nada()
    {
        await InicializarAsync();
        await InicializarAsync();

        var (permisos, usuarios, roles) = await ConDbAsync(async db => (
            await db.Permisos.CountAsync(CancellationToken),
            await db.Usuarios.CountAsync(CancellationToken),
            await db.Roles.CountAsync(CancellationToken)));

        Assert.Equal(Permisos.Todos.Count, permisos);
        Assert.Equal(1, usuarios);
        Assert.Equal(2 + RolesIniciales.Todos.Count, roles);
    }

    [Fact]
    public async Task Un_permiso_que_el_superadmin_quito_al_administrador_sigue_quitado()
    {
        await InicializarAsync();
        await ConDbAsync(async db =>
        {
            var administrador = await db.Roles.Include(r => r.Permisos).SingleAsync(r => r.Tipo == TipoRol.Admin, CancellationToken);
            administrador.AsignarPermisos(Permisos.Todos.Where(p => p != Permisos.VentasAnular), Superadmin);
            await db.SaveChangesAsync(CancellationToken);
        });

        await InicializarAsync();

        var administrador = await ConDbAsync(db => db.Roles.Include(r => r.Permisos).SingleAsync(r => r.Tipo == TipoRol.Admin, CancellationToken));
        Assert.DoesNotContain(Permisos.VentasAnular, administrador.PermisosEfectivos());
        Assert.NotNull(administrador.ActualizadoEn);
    }

    [Fact]
    public async Task Un_permiso_que_aparece_por_primera_vez_se_da_solo_al_administrador()
    {
        await InicializarAsync();

        // Simula una entrega nueva: el permiso no está en la tabla, como si recién se hubiera programado.
        await ConDbAsync(db => db.Permisos.Where(p => p.Codigo == Permisos.ReservasCrear).ExecuteDeleteAsync(CancellationToken));

        await InicializarAsync();

        var roles = await ConDbAsync(db => db.Roles.Include(r => r.Permisos)
            .ToDictionaryAsync(r => r.Nombre, r => r.PermisosEfectivos(), CancellationToken));
        Assert.Contains(Permisos.ReservasCrear, roles[Rol.NombreAdministrador]);
        Assert.DoesNotContain(Permisos.ReservasCrear, roles["Vendedor"]);
    }
}

public class InicializadorSinConfiguracionTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    protected override Dictionary<string, string?> Configuracion() => new()
    {
        ["Superadmin:Usuario"] = "no válido",
    };

    [Fact]
    public async Task Sin_superadmin_y_con_configuracion_invalida_no_arranca_y_explica_que_falta()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(InicializarAsync);

        Assert.Contains("Superadmin:Telefono", error.Message);
        Assert.Contains("Superadmin:Usuario", error.Message);
        Assert.Contains("Superadmin:Contrasena", error.Message);
        Assert.DoesNotContain(ContrasenaSuperadmin, error.Message);
    }
}
