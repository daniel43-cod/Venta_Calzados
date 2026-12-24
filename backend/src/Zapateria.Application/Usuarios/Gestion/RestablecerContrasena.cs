using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>
/// Quien gestiona al usuario le asigna una contraseña nueva; el usuario puede quedarse con ella (no se le obliga a cambiarla).
/// Se cierran sus sesiones abiertas y se quita cualquier bloqueo por intentos fallidos.
/// </summary>
public sealed class RestablecerContrasena(
    IZapateriaDbContext db,
    IActorActual actorActual,
    IHasherContrasenas hasher,
    RevocadorSesiones revocador,
    TimeProvider reloj)
{
    public async Task<Resultado> EjecutarAsync(long usuarioId, SolicitudRestablecerContrasena solicitud, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var usuario = await db.BuscarVisibleAsync(usuarioId, actor, cancellationToken);
        if (usuario is null)
        {
            return ErroresUsuarios.NoEncontrado;
        }

        var permitido = PoliticaJerarquia.PuedeGestionar(actor, usuario.Id, usuario.Rol.Tipo);
        if (permitido.EsFalla)
        {
            return permitido;
        }

        usuario.EstablecerPasswordHash(hasher.Calcular(solicitud.ContrasenaNueva));
        await revocador.RevocarAsync(usuario.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Resultado.Exito();
    }
}
