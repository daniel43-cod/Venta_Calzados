using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>
/// Inicia sesión con nombre de usuario y contraseña. Cuenta los intentos fallidos y bloquea la cuenta
/// al llegar al máximo. Un usuario o rol inactivo no entra.
/// </summary>
public sealed class IniciarSesion(
    IZapateriaDbContext db,
    IHasherContrasenas hasher,
    EmisorSesion emisor,
    TimeProvider reloj,
    IOptions<OpcionesSesion> opciones)
{
    public async Task<Resultado<SesionIniciada>> EjecutarAsync(SolicitudInicioSesion solicitud, CancellationToken cancellationToken)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var nombreUsuario = NombreUsuario.Normalizar(solicitud.NombreUsuario);
        var usuario = await db.Usuarios
            .Include(u => u.Rol).ThenInclude(r => r.Permisos)
            .SingleOrDefaultAsync(u => u.NombreUsuario == nombreUsuario, cancellationToken);

        if (usuario is null)
        {
            hasher.Verificar(null, solicitud.Contrasena);
            return ErroresSesion.CredencialesInvalidas;
        }

        if (usuario.EstaBloqueado(ahora))
        {
            return ErroresSesion.CuentaBloqueada;
        }

        var verificacion = hasher.Verificar(usuario.PasswordHash, solicitud.Contrasena);
        if (verificacion == VerificacionContrasena.Incorrecta)
        {
            return await RegistrarFalloAsync(usuario, ahora, cancellationToken);
        }

        // Solo se dice que la cuenta está inactiva a quien demostró conocer la contraseña.
        if (!usuario.PuedeIniciarSesion())
        {
            return ErroresSesion.CuentaInactiva;
        }

        if (verificacion == VerificacionContrasena.CorrectaRequiereRehash)
        {
            usuario.EstablecerPasswordHash(hasher.Calcular(solicitud.Contrasena));
        }

        usuario.RegistrarIngresoExitoso();
        var sesion = emisor.Emitir(usuario, ahora);
        await db.SaveChangesAsync(cancellationToken);
        return sesion;
    }

    private async Task<Resultado<SesionIniciada>> RegistrarFalloAsync(Usuario usuario, DateTime ahora, CancellationToken cancellationToken)
    {
        var politica = new PoliticaBloqueo(opciones.Value.IntentosMaximos, TimeSpan.FromMinutes(opciones.Value.MinutosBloqueo));
        usuario.RegistrarIntentoFallido(ahora, politica);
        await db.SaveChangesAsync(cancellationToken);

        return usuario.EstaBloqueado(ahora)
            ? ErroresSesion.CuentaBloqueada
            : ErroresSesion.CredencialesInvalidas;
    }
}
