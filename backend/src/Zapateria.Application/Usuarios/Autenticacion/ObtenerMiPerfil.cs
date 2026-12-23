using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Autenticacion;

public sealed class ObtenerMiPerfil(IZapateriaDbContext db)
{
    public async Task<Resultado<PerfilUsuario>> EjecutarAsync(long usuarioId, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios
            .AsNoTracking()
            .Include(u => u.Rol).ThenInclude(r => r.Permisos)
            .SingleOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);

        return usuario is null ? ErroresSesion.SesionInvalida : PerfilUsuario.Desde(usuario);
    }
}
