using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Gestion;

public sealed class ObtenerUsuario(IZapateriaDbContext db, IActorActual actorActual)
{
    public async Task<Resultado<UsuarioResumen>> EjecutarAsync(long usuarioId, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var usuario = await db.Usuarios
            .AsNoTracking()
            .VisiblesPara(actor)
            .Where(u => u.Id == usuarioId)
            .ComoResumen(actor)
            .SingleOrDefaultAsync(cancellationToken);

        return usuario is null ? ErroresUsuarios.NoEncontrado : usuario;
    }
}
