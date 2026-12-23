using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Usuarios.Autenticacion;

namespace Zapateria.Api.Controladores;

/// <summary>Lo que recibe el panel al iniciar o renovar sesión. El token de renovación va aparte, en la cookie HttpOnly.</summary>
public sealed record RespuestaSesion(string TokenAcceso, DateTime ExpiraEn, PerfilUsuario Perfil);

/// <summary>
/// Inicio, renovación y cierre de sesión, y cambio de la propia contraseña. Todo lo que usa la cookie de renovación
/// vive bajo esta ruta, porque la cookie solo viaja aquí. Inicio, renovación y cierre son públicos (quien los llama
/// todavía no tiene un token de acceso vigente) y se protegen con límite de peticiones y bloqueo por intentos fallidos.
/// </summary>
[ApiController]
[Route("api/autenticacion")]
[Produces("application/json")]
public sealed class AutenticacionController(IUsuarioActual usuarioActual) : ControllerBase
{
    /// <summary>Inicia sesión con nombre de usuario y contraseña.</summary>
    [HttpPost("inicio-sesion")]
    [AllowAnonymous]
    [EnableRateLimiting(ConfiguracionSeguridad.PoliticaLimiteInicioSesion)]
    [ProducesResponseType<RespuestaSesion>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> IniciarSesion(
        SolicitudInicioSesion solicitud, [FromServices] IniciarSesion caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(solicitud, cancellationToken);
        return resultado.EsExito ? Sesion(resultado.Valor) : this.Problema(resultado.Error);
    }

    /// <summary>Renueva la sesión con la cookie de renovación y la rota.</summary>
    [HttpPost("renovacion")]
    [AllowAnonymous]
    [EnableRateLimiting(ConfiguracionSeguridad.PoliticaLimiteRenovacion)]
    [ProducesResponseType<RespuestaSesion>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Renovar([FromServices] RenovarSesion caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(CookieRefresco.Leer(Request), cancellationToken);
        if (resultado.EsFalla)
        {
            CookieRefresco.Borrar(Response);
            return this.Problema(resultado.Error);
        }

        return Sesion(resultado.Valor);
    }

    /// <summary>Cierra la sesión de este equipo. Funciona aunque el token de acceso ya haya vencido.</summary>
    [HttpPost("cierre-sesion")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CerrarSesion([FromServices] CerrarSesion caso, CancellationToken cancellationToken)
    {
        await caso.EjecutarAsync(CookieRefresco.Leer(Request), cancellationToken);
        CookieRefresco.Borrar(Response);
        return NoContent();
    }

    /// <summary>
    /// Cambia la propia contraseña escribiendo la actual (es parte de Mi cuenta: solo exige sesión activa).
    /// Cierra las sesiones de los otros equipos y conserva la de este, que se reconoce por su cookie.
    /// </summary>
    [HttpPut("contrasena")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CambiarContrasena(
        SolicitudCambioContrasena solicitud, [FromServices] CambiarMiContrasena caso, CancellationToken cancellationToken)
    {
        var usuarioId = usuarioActual.Id ?? throw new InvalidOperationException("Petición autorizada sin usuario en el token.");
        var resultado = await caso.EjecutarAsync(usuarioId, CookieRefresco.Leer(Request), solicitud, cancellationToken);
        return resultado.EsExito ? NoContent() : this.Problema(resultado.Error);
    }

    private OkObjectResult Sesion(SesionIniciada sesion)
    {
        CookieRefresco.Escribir(Response, sesion.TokenRefresco, sesion.RefrescoExpiraEn);
        return Ok(new RespuestaSesion(sesion.Acceso.Valor, sesion.Acceso.ExpiraEn, sesion.Perfil));
    }
}
