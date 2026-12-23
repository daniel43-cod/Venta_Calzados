using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Gestión de usuarios internos. Exige <c>usuarios.gestionar</c>; además, cada acción respeta la jerarquía:
/// solo se ven y gestionan usuarios de nivel inferior (y uno mismo, solo para editar sus datos).
/// </summary>
[ApiController]
[Route("api/usuarios")]
[ExigePermiso(Permisos.UsuariosGestionar)]
[Produces("application/json")]
public sealed class UsuariosController : ControllerBase
{
    /// <summary>Lista paginada, con búsqueda por nombre, apellido, usuario o teléfono.</summary>
    [HttpGet]
    [ProducesResponseType<Pagina<UsuarioResumen>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] ConsultaUsuarios consulta, [FromServices] ListarUsuarios caso, CancellationToken cancellationToken) =>
        Ok(await caso.EjecutarAsync(consulta, cancellationToken));

    /// <summary>Roles que puedes asignar al crear o editar un usuario.</summary>
    [HttpGet("roles-asignables")]
    [ProducesResponseType<IReadOnlyList<RolAsignable>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> RolesAsignables([FromServices] ListarRolesAsignables caso, CancellationToken cancellationToken) =>
        Ok(await caso.EjecutarAsync(cancellationToken));

    [HttpGet("{id:long}")]
    [ProducesResponseType<UsuarioResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, [FromServices] ObtenerUsuario caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(id, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    [HttpPost]
    [ProducesResponseType<UsuarioResumen>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(
        SolicitudCrearUsuario solicitud, [FromServices] CrearUsuario caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(solicitud, cancellationToken);
        return resultado.EsExito
            ? CreatedAtAction(nameof(Obtener), new { id = resultado.Valor.Id }, resultado.Valor)
            : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<UsuarioResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(
        long id, SolicitudActualizarUsuario solicitud, [FromServices] ActualizarUsuario caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(id, solicitud, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    /// <summary>Activa o desactiva (nada se borra). Al desactivar se cierran sus sesiones.</summary>
    [HttpPut("{id:long}/estado")]
    [ProducesResponseType<UsuarioResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        long id, SolicitudEstado solicitud, [FromServices] CambiarEstadoUsuario caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(id, solicitud.Activo, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    /// <summary>Asigna una contraseña nueva. El usuario puede quedarse con ella. Se cierran sus sesiones.</summary>
    [HttpPut("{id:long}/contrasena")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RestablecerContrasena(
        long id, SolicitudRestablecerContrasena solicitud, [FromServices] RestablecerContrasena caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(id, solicitud, cancellationToken);
        return resultado.EsExito ? NoContent() : this.Problema(resultado.Error);
    }
}
