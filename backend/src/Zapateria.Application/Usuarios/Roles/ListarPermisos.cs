using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Roles;

/// <summary>
/// Catálogo de permisos agrupado por módulo, en el orden del código. Sale directo de <see cref="Permisos.Catalogo"/>
/// (la tabla "permisos" es su copia). No se pagina: es un catálogo fijo y corto que el panel muestra completo.
/// </summary>
public sealed class ListarPermisos
{
    private static readonly IReadOnlyList<ModuloDePermisos> PorModulo = Permisos.Catalogo
        .GroupBy(p => p.Modulo)
        .Select(g => new ModuloDePermisos(g.Key, g.Select(p => new PermisoDelCatalogo(p.Codigo, p.Descripcion)).ToList()))
        .ToList();

    public IReadOnlyList<ModuloDePermisos> Ejecutar() => PorModulo;
}
