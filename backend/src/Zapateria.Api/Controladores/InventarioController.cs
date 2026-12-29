using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Comun;
using Zapateria.Application.Inventario;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Existencias por talla e historial de movimientos. Todo exige <c>inventario.ver</c>; los costos solo llegan a quien
/// además tiene <c>inventario.ver_costos</c>. La existencia no se edita aquí: cambia con compras, ajustes y ventas.
/// </summary>
[ApiController]
[Route("api/inventario")]
[Produces("application/json")]
[ExigePermiso(Permisos.InventarioVer)]
public sealed class InventarioController : ControllerBase
{
    [HttpGet("productos")]
    [ProducesResponseType<Pagina<ExistenciasProducto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] ConsultaInventario consulta, [FromServices] ExistenciasInventario caso, CancellationToken cancellationToken) =>
        Ok(await caso.ListarAsync(consulta, cancellationToken));

    [HttpGet("productos/{id:long}")]
    [ProducesResponseType<ExistenciasProducto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, [FromServices] ExistenciasInventario caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.ObtenerAsync(id, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    [HttpGet("variantes/{varianteId:long}/movimientos")]
    [ProducesResponseType<Pagina<MovimientoResumen>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarMovimientos(
        long varianteId,
        [FromQuery] ConsultaMovimientos consulta,
        [FromServices] HistorialMovimientos caso,
        CancellationToken cancellationToken)
    {
        var resultado = await caso.ListarAsync(varianteId, consulta, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }
}
