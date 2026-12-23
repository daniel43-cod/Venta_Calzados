using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>
/// Roles activos que el actor puede asignar (de nivel inferior al suyo), para el formulario de usuario.
/// Va con el permiso de usuarios: quien gestiona usuarios necesita elegir un rol aunque no gestione roles.
/// La lista es corta (los roles de una tienda), por eso no se pagina.
/// </summary>
public sealed class ListarRolesAsignables(IZapateriaDbContext db, IActorActual actorActual)
{
    public async Task<IReadOnlyList<RolAsignable>> EjecutarAsync(CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var tiposInferiores = ConsultasUsuarios.TiposInferiores(actor.Tipo);

        return await db.Roles
            .AsNoTracking()
            .Where(r => r.Activo && tiposInferiores.Contains(r.Tipo))
            .OrderBy(r => r.Nombre)
            .Select(r => new RolAsignable(r.Id, r.Nombre))
            .ToListAsync(cancellationToken);
    }
}
