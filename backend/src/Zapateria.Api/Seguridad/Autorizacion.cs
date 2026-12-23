using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Zapateria.Application.Usuarios.Autenticacion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Seguridad;

/// <summary>Exige un permiso del catálogo. Uso: <c>[ExigePermiso(Permisos.UsuariosGestionar)]</c>.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ExigePermisoAttribute(string permiso) : AuthorizeAttribute(permiso);

/// <summary>El usuario del token sigue activo y su rol también.</summary>
public sealed class RequisitoUsuarioActivo : IAuthorizationRequirement;

/// <summary>El rol del usuario tiene el permiso indicado (y el usuario sigue activo).</summary>
public sealed record RequisitoPermiso(string Permiso) : IAuthorizationRequirement;

/// <summary>Atiende ambos requisitos consultando el nivel y los permisos del usuario (con caché).</summary>
internal sealed class ManejadorAutorizacion(IServicioActores actores) : IAuthorizationHandler
{
    public async Task HandleAsync(AuthorizationHandlerContext context)
    {
        var pendientes = context.PendingRequirements
            .Where(r => r is RequisitoUsuarioActivo or RequisitoPermiso)
            .ToList();
        if (pendientes.Count == 0)
        {
            return;
        }

        var actor = await ObtenerActorAsync(context);
        if (actor is null)
        {
            return;
        }

        foreach (var requisito in pendientes)
        {
            if (requisito is RequisitoUsuarioActivo || (requisito is RequisitoPermiso p && actor.Tiene(p.Permiso)))
            {
                context.Succeed(requisito);
            }
        }
    }

    private Task<ActorSeguridad?> ObtenerActorAsync(AuthorizationHandlerContext context)
    {
        var sub = context.User.FindFirst(UsuarioActualHttp.ClaimId)?.Value;
        return long.TryParse(sub, NumberStyles.None, CultureInfo.InvariantCulture, out var usuarioId)
            ? actores.ObtenerAsync(usuarioId, CancellationToken.None)
            : Task.FromResult<ActorSeguridad?>(null);
    }
}
