using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>
/// Renueva la sesión con el token de renovación y lo rota (el usado queda revocado y se entrega uno nuevo).
/// Si alguien presenta un token que ya fue rotado hace rato, se asume que lo robaron y se cierran todas las sesiones del usuario.
/// </summary>
public sealed class RenovarSesion(
    IZapateriaDbContext db,
    IGeneradorTokens generador,
    EmisorSesion emisor,
    RevocadorSesiones revocador,
    TimeProvider reloj,
    IOptions<OpcionesSesion> opciones,
    ILogger<RenovarSesion> logger)
{
    public async Task<Resultado<SesionIniciada>> EjecutarAsync(string? tokenRefresco, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(tokenRefresco))
        {
            return ErroresSesion.SesionInvalida;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var hash = generador.CalcularHashRefresco(tokenRefresco);
        var token = await db.TokensRefresco.SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (token is null)
        {
            return ErroresSesion.SesionInvalida;
        }

        if (token.EstaRevocado)
        {
            await ResponderAReusoAsync(token.UsuarioId, token.RevocadoEn!.Value, ahora, cancellationToken);
            return ErroresSesion.SesionInvalida;
        }

        if (!token.EstaVigente(ahora))
        {
            return ErroresSesion.SesionInvalida;
        }

        var usuario = await db.Usuarios
            .Include(u => u.Rol).ThenInclude(r => r.Permisos)
            .SingleAsync(u => u.Id == token.UsuarioId, cancellationToken);

        token.Revocar(ahora);
        if (!usuario.PuedeIniciarSesion())
        {
            await db.SaveChangesAsync(cancellationToken);
            return ErroresSesion.SesionInvalida;
        }

        var sesion = emisor.Emitir(usuario, ahora);
        await db.SaveChangesAsync(cancellationToken);
        return sesion;
    }

    private async Task ResponderAReusoAsync(long usuarioId, DateTime revocadoEn, DateTime ahora, CancellationToken cancellationToken)
    {
        var dentroDeGracia = ahora - revocadoEn <= TimeSpan.FromSeconds(opciones.Value.SegundosGraciaReuso);
        if (dentroDeGracia)
        {
            return;
        }

        logger.LogWarning("Se presentó un token de renovación ya usado del usuario {UsuarioId}; se cierran todas sus sesiones.", usuarioId);
        await revocador.RevocarAsync(usuarioId, ahora, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
