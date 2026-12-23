using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Roles;

/// <summary>
/// Edita nombre, descripción y permisos de un rol. Del rol Administrador (solo lo ve el superadmin)
/// únicamente cambian los permisos. Los cambios aplican de inmediato a los usuarios con sesión.
/// </summary>
public sealed class ActualizarRol(IZapateriaDbContext db, IActorActual actorActual, CacheActores cache)
{
    public async Task<Resultado<RolResumen>> EjecutarAsync(long rolId, SolicitudRol solicitud, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var rol = await db.BuscarVisibleAsync(rolId, actor, cancellationToken);
        if (rol is null)
        {
            return ErroresRoles.NoEncontrado;
        }

        var datos = await ActualizarDatosSiCambianAsync(rol, solicitud, cancellationToken);
        if (datos.EsFalla)
        {
            return datos.Error;
        }

        var permisos = rol.AsignarPermisos(solicitud.Permisos, actor);
        if (permisos.EsFalla)
        {
            return permisos.Error;
        }

        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidarTodo();
        return await db.ResumenAsync(rol.Id, cancellationToken);
    }

    private async Task<Resultado> ActualizarDatosSiCambianAsync(Rol rol, SolicitudRol solicitud, CancellationToken cancellationToken)
    {
        var descripcion = string.IsNullOrWhiteSpace(solicitud.Descripcion) ? null : solicitud.Descripcion.Trim();
        var cambian = solicitud.Nombre.Trim() != rol.Nombre || descripcion != rol.Descripcion;
        if (!cambian)
        {
            return Resultado.Exito();
        }

        if (await db.NombreEnUsoAsync(solicitud.Nombre, rol.Id, cancellationToken))
        {
            return ErroresRoles.NombreEnUso;
        }

        return rol.ActualizarDatos(solicitud.Nombre, descripcion);
    }
}
