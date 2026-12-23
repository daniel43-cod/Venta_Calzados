using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>
/// Cierra las sesiones abiertas de un usuario revocando sus tokens de renovación.
/// No guarda: el llamador lo hace en el mismo SaveChanges que el resto del cambio, para que sea atómico.
/// </summary>
public sealed class RevocadorSesiones(IZapateriaDbContext db)
{
    public async Task RevocarAsync(long usuarioId, DateTime ahora, CancellationToken cancellationToken, string? exceptoHash = null)
    {
        var abiertos = await db.TokensRefresco
            .Where(t => t.UsuarioId == usuarioId && t.RevocadoEn == null && t.TokenHash != exceptoHash)
            .ToListAsync(cancellationToken);

        foreach (var token in abiertos)
        {
            token.Revocar(ahora);
        }
    }
}
