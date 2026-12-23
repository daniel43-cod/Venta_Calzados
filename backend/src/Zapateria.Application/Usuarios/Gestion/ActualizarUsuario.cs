using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Gestion;

/// <summary>
/// Edita un usuario. Nombre, apellido y teléfono los edita uno mismo o quien lo gestiona;
/// el nombre de usuario y el rol solo los cambia quien lo gestiona, nunca el propio usuario.
/// </summary>
public sealed class ActualizarUsuario(
    IZapateriaDbContext db,
    IActorActual actorActual,
    VerificadorUnicidad unicidad,
    CacheActores cache)
{
    public async Task<Resultado<UsuarioResumen>> EjecutarAsync(
        long usuarioId, SolicitudActualizarUsuario solicitud, CancellationToken cancellationToken)
    {
        var actor = await actorActual.ObtenerAsync(cancellationToken);
        var usuario = await db.BuscarVisibleAsync(usuarioId, actor, cancellationToken);
        if (usuario is null)
        {
            return ErroresUsuarios.NoEncontrado;
        }

        var cambioDeCuenta = await AplicarCambiosDeCuentaAsync(usuario, solicitud, actor, cancellationToken);
        if (cambioDeCuenta.EsFalla)
        {
            return cambioDeCuenta.Error;
        }

        if (await unicidad.VerificarAsync(solicitud.NombreUsuario, solicitud.Telefono, usuario.Id, cancellationToken) is { } enUso)
        {
            return enUso;
        }

        usuario.ActualizarDatos(solicitud.Nombre, solicitud.Apellido, solicitud.Telefono);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidarTodo();
        return await db.ResumenAsync(usuario.Id, actor, cancellationToken);
    }

    /// <summary>Nombre de usuario y rol: solo se tocan si cambian, y entonces exigen poder gestionar al usuario.</summary>
    private async Task<Resultado> AplicarCambiosDeCuentaAsync(
        Usuario usuario, SolicitudActualizarUsuario solicitud, ActorSeguridad actor, CancellationToken cancellationToken)
    {
        var cambiaNombreUsuario = NombreUsuario.Normalizar(solicitud.NombreUsuario) != usuario.NombreUsuario;
        var cambiaRol = solicitud.RolId != usuario.RolId;
        if (!cambiaNombreUsuario && !cambiaRol)
        {
            return Resultado.Exito();
        }

        var permitido = PoliticaJerarquia.PuedeGestionar(actor, usuario.Id, usuario.Rol.Tipo);
        if (permitido.EsFalla)
        {
            return permitido;
        }

        if (cambiaNombreUsuario)
        {
            usuario.CambiarNombreUsuario(solicitud.NombreUsuario);
        }

        return cambiaRol ? await CambiarRolAsync(usuario, solicitud.RolId, actor, cancellationToken) : Resultado.Exito();
    }

    private async Task<Resultado> CambiarRolAsync(Usuario usuario, long rolId, ActorSeguridad actor, CancellationToken cancellationToken)
    {
        var rol = await db.Roles.SingleOrDefaultAsync(r => r.Id == rolId, cancellationToken);
        if (rol is null)
        {
            return ErroresUsuarios.RolInexistente;
        }

        var permitido = PoliticaJerarquia.PuedeAsignarRol(actor, rol);
        return permitido.EsFalla ? permitido : usuario.CambiarRol(rol);
    }
}
