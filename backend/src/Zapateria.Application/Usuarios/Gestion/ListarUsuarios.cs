using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>Lista paginada de los usuarios que el actor puede ver; los de su nivel o superior no aparecen.</summary>
public sealed class ListarUsuarios(IZapateriaDbContext db, IActorActual actorActual)
{
    public async Task<Pagina<UsuarioResumen>> EjecutarAsync(ConsultaUsuarios consulta, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var usuarios = db.Usuarios.AsNoTracking().VisiblesPara(actor);

        if (consulta.Activo is { } activo)
        {
            usuarios = usuarios.Where(u => u.Activo == activo);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            usuarios = usuarios.Where(u =>
                u.Nombre.ToLower().Contains(texto)
                || u.Apellido.ToLower().Contains(texto)
                || u.NombreUsuario.Contains(texto)
                || u.Telefono.Contains(texto));
        }

        return await usuarios
            .OrderBy(u => u.Apellido).ThenBy(u => u.Nombre).ThenBy(u => u.Id)
            .ComoResumen(actor)
            .PaginarAsync(consulta, cancellationToken);
    }
}
