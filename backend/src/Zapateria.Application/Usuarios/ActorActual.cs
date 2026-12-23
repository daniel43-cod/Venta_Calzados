using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios;

public interface IActorActual
{
    /// <summary>Quien hace la petición, con su nivel y sus permisos efectivos.</summary>
    Task<ActorSeguridad> ObtenerAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Los endpoints que lo usan ya pasaron la política de autorización, que garantiza un usuario activo;
/// por eso, si no hay actor, es un error de programación y no un caso de negocio.
/// </summary>
internal sealed class ActorActual(IUsuarioActual usuarioActual, IServicioActores actores) : IActorActual
{
    public async Task<ActorSeguridad> ObtenerAsync(CancellationToken cancellationToken)
    {
        var id = usuarioActual.Id ?? throw new InvalidOperationException("La petición no tiene usuario.");
        return await actores.ObtenerAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("El usuario de la petición no está activo.");
    }
}
