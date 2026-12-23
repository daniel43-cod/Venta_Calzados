using System.Reflection;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Dominio.Seguridad;

public class PermisosTests
{
    [Fact]
    public void Todos_los_permisos_son_unicos()
    {
        Assert.Equal(Permisos.Todos.Count, Permisos.Todos.Distinct().Count());
    }

    [Fact]
    public void Cada_constante_de_permiso_esta_en_el_catalogo()
    {
        var constantes = typeof(Permisos)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral)
            .Select(f => (string)f.GetRawConstantValue()!);

        Assert.All(constantes, codigo => Assert.Contains(codigo, Permisos.Todos));
    }

    [Fact]
    public void Cada_permiso_tiene_un_modulo_conocido_y_una_descripcion()
    {
        var modulos = typeof(ModulosPermiso)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToHashSet();

        Assert.All(Permisos.Catalogo, p =>
        {
            Assert.Contains(p.Modulo, modulos);
            Assert.False(string.IsNullOrWhiteSpace(p.Descripcion));
        });
    }

    [Fact]
    public void Los_permisos_exclusivos_de_administracion_existen_en_el_catalogo()
    {
        Assert.All(Permisos.ExclusivosDeAdministracion, codigo => Assert.True(Permisos.Existe(codigo)));
    }
}
