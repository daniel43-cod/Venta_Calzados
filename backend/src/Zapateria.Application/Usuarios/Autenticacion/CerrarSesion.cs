using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>Cierra la sesión actual revocando su token de renovación. Siempre termina bien, aunque el token ya no exista.</summary>
public sealed class CerrarSesion(IZapateriaDbContext db, IGeneradorTokens generador, TimeProvider reloj)
{
    public async Task EjecutarAsync(string? tokenRefresco, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tokenRefresco))
        {
            return;
        }

        var hash = generador.CalcularHashRefresco(tokenRefresco);
        var token = await db.TokensRefresco.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (token is null || token.EstaRevocado)
        {
            return;
        }

        token.Revocar(reloj.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancellationToken);
    }
}
