using Microsoft.EntityFrameworkCore;
using Npgsql;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

/// <summary>Las reglas también viven en la base: aunque el código fallara, PostgreSQL rechaza datos inválidos.</summary>
public class RestriccionesBaseDatosTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    [Fact]
    public async Task La_base_rechaza_un_segundo_superadmin()
    {
        await InicializarAsync();

        var error = await GuardarUsuarioAsync(rolDe: TipoRol.Superadmin, telefono: "55551111", nombreUsuario: "otro");

        Assert.Equal("ux_usuarios_un_superadmin", error.ConstraintName);
    }

    [Theory]
    [InlineData("5555123")]
    [InlineData("5555-123")]
    [InlineData("abcdefgh")]
    public async Task La_base_rechaza_un_telefono_que_no_tiene_8_digitos(string telefono)
    {
        await InicializarAsync();

        var error = await GuardarUsuarioAsync(rolDe: TipoRol.Normal, telefono: telefono, nombreUsuario: "ana");

        Assert.Equal("ck_usuarios_telefono", error.ConstraintName);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ana lopez")]
    [InlineData("ana@lopez")]
    [InlineData("ñandú")]
    public async Task La_base_rechaza_un_nombre_de_usuario_con_formato_invalido(string nombreUsuario)
    {
        await InicializarAsync();

        var error = await GuardarUsuarioAsync(rolDe: TipoRol.Normal, telefono: "55551111", nombreUsuario: nombreUsuario);

        Assert.Equal("ck_usuarios_nombre_usuario", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_un_telefono_repetido()
    {
        await InicializarAsync();

        var error = await GuardarUsuarioAsync(rolDe: TipoRol.Normal, telefono: "55550000", nombreUsuario: "ana");

        Assert.Equal("ix_usuarios_telefono", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_un_nombre_de_usuario_repetido_aunque_cambien_las_mayusculas()
    {
        await InicializarAsync();

        var error = await GuardarUsuarioAsync(rolDe: TipoRol.Normal, telefono: "55551111", nombreUsuario: "DUENO.Ceniza");

        Assert.Equal("ix_usuarios_nombre_usuario", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_un_nombre_de_rol_repetido_aunque_cambien_las_mayusculas()
    {
        await InicializarAsync();

        var error = await ConDbAsync(async db =>
        {
            db.Roles.Add(Rol.CrearNormal("VENDEDOR", null));
            return await CapturarAsync(db);
        });

        Assert.Equal("ix_roles_nombre", error.ConstraintName);
    }

    private Task<PostgresException> GuardarUsuarioAsync(TipoRol rolDe, string telefono, string nombreUsuario) =>
        ConDbAsync(async db =>
        {
            var rol = await db.Roles.FirstAsync(r => r.Tipo == rolDe, CancellationToken);
            db.Usuarios.Add(Usuario.Crear("Ana", "López", telefono, nombreUsuario, "hash", rol).Valor);
            return await CapturarAsync(db);
        });

    private static async Task<PostgresException> CapturarAsync(DbContext db)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(CancellationToken));
        return Assert.IsType<PostgresException>(error.InnerException);
    }
}
