using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Roles;

/// <summary>Crea un rol normal con sus permisos. Nadie da permisos que no tiene ni los exclusivos de administración.</summary>
public sealed class CrearRol(IZapateriaDbContext db, IActorActual actorActual)
{
    public async Task<Resultado<RolResumen>> EjecutarAsync(SolicitudRol solicitud, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        if (await db.NombreEnUsoAsync(solicitud.Nombre, exceptoId: null, cancellationToken))
        {
            return ErroresRoles.NombreEnUso;
        }

        var rol = Rol.CrearNormal(solicitud.Nombre, solicitud.Descripcion);
        var asignacion = rol.AsignarPermisos(solicitud.Permisos, actor);
        if (asignacion.EsFalla)
        {
            return asignacion.Error;
        }

        db.Roles.Add(rol);
        await db.SaveChangesAsync(cancellationToken);
        return await db.ResumenAsync(rol.Id, cancellationToken);
    }
}
