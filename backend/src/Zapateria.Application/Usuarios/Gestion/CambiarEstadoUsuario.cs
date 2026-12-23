using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>Activa o desactiva un usuario (nunca se borra). Al desactivarlo se cierran todas sus sesiones.</summary>
public sealed class CambiarEstadoUsuario(
    IZapateriaDbContext db,
    IActorActual actorActual,
    RevocadorSesiones revocador,
    CacheActores cache,
    TimeProvider reloj)
{
    public async Task<Resultado<UsuarioResumen>> EjecutarAsync(long usuarioId, bool activo, CancellationToken cancellationToken)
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
            return permitido.Error;
        }

        if (activo)
        {
            usuario.Activar();
        }
        else
        {
            usuario.Desactivar();
            await revocador.RevocarAsync(usuario.Id, reloj.GetUtcNow().UtcDateTime, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidarTodo();
        return await db.ResumenAsync(usuario.Id, actor, cancellationToken);
    }
}
