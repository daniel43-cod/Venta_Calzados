using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios.Gestion;
using Zapateria.Application.Usuarios.Roles;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>Roles y sus permisos. Exige <c>roles.gestionar</c>; solo se ven y gestionan roles de nivel inferior.</summary>
[ApiController]
[Route("api/roles")]
[ExigePermiso(Permisos.RolesGestionar)]
[Produces("application/json")]
public sealed class RolesController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Pagina<RolResumen>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] ConsultaRoles consulta, [FromServices] ListarRoles caso, CancellationToken cancellationToken) =>
        Ok(await caso.EjecutarAsync(consulta, cancellationToken));

    [HttpPost]
    [ProducesResponseType<RolResumen>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(SolicitudRol solicitud, [FromServices] CrearRol caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(solicitud, cancellationToken);
        return resultado.EsExito
            ? Created($"/api/roles/{resultado.Valor.Id}", resultado.Valor)
            : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<RolResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(
        long id, SolicitudRol solicitud, [FromServices] ActualizarRol caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(id, solicitud, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    /// <summary>Activa o desactiva. Un rol con usuarios activos no se desactiva.</summary>
    [HttpPut("{id:long}/estado")]
    [ProducesResponseType<RolResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CambiarEstado(
        long id, SolicitudEstado solicitud, [FromServices] CambiarEstadoRol caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.EjecutarAsync(id, solicitud.Activo, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }
}

/// <summary>Catálogo fijo de permisos, agrupado por módulo, para asignarlos a los roles.</summary>
[ApiController]
[Route("api/permisos")]
[ExigePermiso(Permisos.RolesGestionar)]
[Produces("application/json")]
public sealed class PermisosController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ModuloDePermisos>>(StatusCodes.Status200OK)]
    public IActionResult Listar([FromServices] ListarPermisos caso) => Ok(caso.Ejecutar());
}
