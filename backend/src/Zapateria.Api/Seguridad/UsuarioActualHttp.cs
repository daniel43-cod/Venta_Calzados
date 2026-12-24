using System.Globalization;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Api.Seguridad;

/// <summary>Lee el id del usuario del token de la petición (claim "sub"). Sin petición o sin sesión, es vacío.</summary>
internal sealed class UsuarioActualHttp(IHttpContextAccessor accesor) : IUsuarioActual
{
    public const string ClaimId = "sub";

    public long? Id =>
        long.TryParse(accesor.HttpContext?.User.FindFirst(ClaimId)?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            ? id
            : null;
}
