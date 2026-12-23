using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>
/// Recuerda por unos minutos quién es cada usuario para la autorización (nivel y permisos efectivos),
/// para no consultar la base en cada petición. Hay una sola instancia de la API, así que al cambiar
/// un usuario o un rol basta con <see cref="InvalidarTodo"/> para que el cambio aplique de inmediato.
/// </summary>
public sealed class CacheActores(TimeProvider reloj, IOptions<OpcionesSesion> opciones)
{
    private sealed record Entrada(ActorSeguridad? Actor, DateTimeOffset Expira);

    private readonly ConcurrentDictionary<long, Entrada> _entradas = new();

    public bool Intentar(long usuarioId, out ActorSeguridad? actor)
    {
        actor = null;
        if (!_entradas.TryGetValue(usuarioId, out var entrada) || entrada.Expira <= reloj.GetUtcNow())
        {
            return false;
        }

        actor = entrada.Actor;
        return true;
    }

    public void Guardar(long usuarioId, ActorSeguridad? actor) =>
        _entradas[usuarioId] = new Entrada(actor, reloj.GetUtcNow().AddMinutes(opciones.Value.MinutosCachePermisos));

    public void InvalidarTodo() => _entradas.Clear();
}
