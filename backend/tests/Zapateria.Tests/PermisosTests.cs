using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests;

public class PermisosTests
{
    [Fact]
    public void Todos_los_permisos_son_unicos()
    {
        Assert.Equal(Permisos.Todos.Count, Permisos.Todos.Distinct().Count());
    }
}
