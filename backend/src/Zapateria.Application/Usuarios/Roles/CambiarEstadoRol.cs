using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Roles;

/// <summary>Activa o desactiva un rol normal. No se desactiva mientras tenga usuarios activos.</summary>
public sealed class CambiarEstadoRol(IZapateriaDbContext db, IActorActual actorActual, CacheActores cache)
{
    public async Task<Resultado<RolResumen>> EjecutarAsync(long rolId, bool activo, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var rol = await db.BuscarVisibleAsync(rolId, actor, cancellationToken);
        if (rol is null)
        {
            return ErroresRoles.NoEncontrado;
        }

        var resultado = activo
            ? rol.Activar()
            : rol.Desactivar(await db.Usuarios.AnyAsync(u => u.RolId == rol.Id && u.Activo, cancellationToken));
        if (resultado.EsFalla)
        {
            return resultado.Error;
        }

        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidarTodo();
        return await db.ResumenAsync(rol.Id, cancellationToken);
    }
}
