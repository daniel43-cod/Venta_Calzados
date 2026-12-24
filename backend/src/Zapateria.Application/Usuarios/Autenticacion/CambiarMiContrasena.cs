using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>
/// El usuario cambia su propia contraseña escribiendo la actual. Se cierran sus demás sesiones abiertas
/// (otros equipos) y se conserva la del equipo desde el que hizo el cambio.
/// </summary>
public sealed class CambiarMiContrasena(
    IZapateriaDbContext db,
    IHasherContrasenas hasher,
    IGeneradorTokens generador,
    RevocadorSesiones revocador,
    TimeProvider reloj)
{
    public async Task<Resultado> EjecutarAsync(
        long usuarioId, string? tokenRefrescoActual, SolicitudCambioContrasena solicitud, CancellationToken cancellationToken)
    {
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Id == usuarioId, cancellationToken);
        if (usuario is null)
        {
            return ErroresSesion.SesionInvalida;
        }

        if (hasher.Verificar(usuario.PasswordHash, solicitud.ContrasenaActual) == VerificacionContrasena.Incorrecta)
        {
            return ErroresSesion.ContrasenaActualIncorrecta;
        }

        usuario.EstablecerPasswordHash(hasher.Calcular(solicitud.ContrasenaNueva));

        var hashActual = string.IsNullOrWhiteSpace(tokenRefrescoActual) ? null : generador.CalcularHashRefresco(tokenRefrescoActual);
        await revocador.RevocarAsync(usuarioId, reloj.GetUtcNow().UtcDateTime, cancellationToken, exceptoHash: hashActual);

        await db.SaveChangesAsync(cancellationToken);
        return Resultado.Exito();
    }
}
