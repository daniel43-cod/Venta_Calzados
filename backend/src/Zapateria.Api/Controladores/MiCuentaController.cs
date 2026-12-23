using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Mi cuenta: es de cualquier usuario con sesión activa, así que no exige un permiso del catálogo.
/// El cambio de contraseña está en <see cref="AutenticacionController"/>, porque necesita la cookie de renovación.
/// </summary>
[ApiController]
[Route("api/mi-cuenta")]
[Authorize]
[Produces("application/json")]
public sealed class MiCuentaController(IUsuarioActual usuarioActual) : ControllerBase
{
    /// <summary>Datos y permisos del usuario con sesión.</summary>
    [HttpGet]
    [ProducesResponseType<PerfilUsuario>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerPerfil([FromServices] ObtenerMiPerfil caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(UsuarioId, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    /// <summary>La política de autorización ya garantizó que hay un usuario válido en el token.</summary>
    private long UsuarioId => usuarioActual.Id ?? throw new InvalidOperationException("Petición autorizada sin usuario en el token.");
}
