using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Comun;
using Zapateria.Application.Compras.Proveedores;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>Proveedores a los que se les compra. Todo exige <c>compras.gestionar</c>. Nada se borra: se desactiva.</summary>
[ApiController]
[Route("api/proveedores")]
[Produces("application/json")]
[ExigePermiso(Permisos.ComprasGestionar)]
public sealed class ProveedoresController(GestionProveedores gestion) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Pagina<ProveedorResumen>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar([FromQuery] ConsultaProveedores consulta, CancellationToken cancellationToken) =>
        Ok(await gestion.ListarAsync(consulta, cancellationToken));

    [HttpPost]
    [ProducesResponseType<ProveedorResumen>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(SolicitudProveedor solicitud, CancellationToken cancellationToken)
    {
        var resultado = await gestion.CrearAsync(solicitud, cancellationToken);
        return resultado.EsExito
            ? Created($"/api/proveedores/{resultado.Valor.Id}", resultado.Valor)
            : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<ProveedorResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(long id, SolicitudProveedor solicitud, CancellationToken cancellationToken) =>
        Responder(await gestion.ActualizarAsync(id, solicitud, cancellationToken));

    [HttpPut("{id:long}/estado")]
    [ProducesResponseType<ProveedorResumen>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(long id, SolicitudEstado solicitud, CancellationToken cancellationToken) =>
        Responder(await gestion.CambiarEstadoAsync(id, solicitud.Activo, cancellationToken));

    private IActionResult Responder(Resultado<ProveedorResumen> resultado) =>
        resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
}
