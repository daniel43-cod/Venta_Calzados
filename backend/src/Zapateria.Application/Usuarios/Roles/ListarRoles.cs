using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;

namespace Zapateria.Application.Usuarios.Roles;

/// <summary>Roles que el actor gestiona: un admin ve los normales; el superadmin, además, el rol Administrador.</summary>
public sealed class ListarRoles(IZapateriaDbContext db, IActorActual actorActual)
{
    public async Task<Pagina<RolResumen>> EjecutarAsync(ConsultaRoles consulta, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var roles = db.Roles.AsNoTracking().VisiblesPara(actor);

        if (consulta.Activo is { } activo)
        {
            roles = roles.Where(r => r.Activo == activo);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            roles = roles.Where(r => r.Nombre.ToLower().Contains(texto));
        }

        return await roles
            .OrderByDescending(r => r.Tipo == Domain.Seguridad.TipoRol.Admin).ThenBy(r => r.Nombre)
            .ComoResumen(db.Usuarios)
            .PaginarAsync(consulta, cancellationToken);
    }
}
