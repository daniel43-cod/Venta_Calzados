using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Dominio.Seguridad;

/// <summary>Actores de ejemplo para las pruebas de jerarquía.</summary>
internal static class Actores
{
    public const long IdSuperadmin = 1;
    public const long IdAdmin = 2;
    public const long IdNormal = 3;

    public static ActorSeguridad Superadmin() => new(IdSuperadmin, TipoRol.Superadmin, TodosLosPermisos());

    public static ActorSeguridad Admin(params string[] sinEstos) =>
        new(IdAdmin, TipoRol.Admin, TodosLosPermisos().Except(sinEstos).ToHashSet());

    public static ActorSeguridad Normal(params string[] permisos) => new(IdNormal, TipoRol.Normal, permisos.ToHashSet());

    private static HashSet<string> TodosLosPermisos() => Permisos.Todos.ToHashSet();
}
