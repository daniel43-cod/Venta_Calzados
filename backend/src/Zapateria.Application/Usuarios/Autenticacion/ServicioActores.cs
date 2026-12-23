using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Autenticacion;

public interface IServicioActores
{
    /// <summary>
    /// Nivel y permisos efectivos del usuario, o nulo si no puede usar el sistema
    /// (no existe, está inactivo o su rol está inactivo).
    /// </summary>
    Task<ActorSeguridad?> ObtenerAsync(long usuarioId, CancellationToken cancellationToken);
}

internal sealed class ServicioActores(IZapateriaDbContext db, CacheActores cache) : IServicioActores
{
    public async Task<ActorSeguridad?> ObtenerAsync(long usuarioId, CancellationToken cancellationToken)
    {
        if (cache.Intentar(usuarioId, out var enCache))
        {
            return enCache;
        }

        var datos = await db.Usuarios
            .AsNoTracking()
            .Where(u => u.Id == usuarioId)
            .Select(u => new
            {
                u.Activo,
                RolActivo = u.Rol.Activo,
                u.Rol.Tipo,
                Permisos = u.Rol.Permisos.Select(p => p.PermisoCodigo).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);

        var actor = datos is { Activo: true, RolActivo: true }
            ? new ActorSeguridad(usuarioId, datos.Tipo, Rol.CalcularPermisosEfectivos(datos.Tipo, datos.Permisos))
            : null;

        cache.Guardar(usuarioId, actor);
        return actor;
    }
}
