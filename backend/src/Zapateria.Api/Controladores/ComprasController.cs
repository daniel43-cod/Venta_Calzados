using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Comun;
using Zapateria.Application.Compras.Registro;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Compras a proveedores: se arman en borrador, se confirman (entran los pares) o se anulan. Todo exige
/// <c>compras.gestionar</c>; anular una confirmada exige además <c>compras.anular</c> (lo revisa el caso de uso).
/// </summary>
[ApiController]
[Route("api/compras")]
[Produces("application/json")]
[ExigePermiso(Permisos.ComprasGestionar)]
public sealed class ComprasController(ConsultasCompras consultas, GestionCompras gestion) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<Pagina<CompraResumen>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar([FromQuery] ConsultaCompras consulta, CancellationToken cancellationToken) =>
        Ok(await consultas.ListarAsync(consulta, cancellationToken));

    [HttpGet("{id:long}")]
    [ProducesResponseType<CompraCompleta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken) =>
        Responder(await consultas.ObtenerAsync(id, cancellationToken));

    /// <summary>Productos activos con sus tallas activas, para agregarlos a una compra (busca por nombre, código, SKU o código de barras).</summary>
    [HttpGet("tallas-disponibles")]
    [ProducesResponseType<Pagina<ProductoParaCompra>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> TallasDisponibles([FromQuery] ConsultaTallasParaCompra consulta, CancellationToken cancellationToken) =>
        Ok(await consultas.BuscarTallasAsync(consulta, cancellationToken));

    [HttpPost]
    [ProducesResponseType<CompraCompleta>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(SolicitudCompra solicitud, CancellationToken cancellationToken)
    {
        var resultado = await gestion.CrearAsync(solicitud, cancellationToken);
        return resultado.EsExito
            ? Created($"/api/compras/{resultado.Valor.Id}", resultado.Valor)
            : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<CompraCompleta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActualizarEncabezado(long id, SolicitudCompra solicitud, CancellationToken cancellationToken) =>
        Responder(await gestion.ActualizarEncabezadoAsync(id, solicitud, cancellationToken));

    /// <summary>Agrega, cambia o quita (cantidad 0) tallas del borrador.</summary>
    [HttpPut("{id:long}/tallas")]
    [ProducesResponseType<CompraCompleta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> FijarTallas(long id, SolicitudTallasCompra solicitud, CancellationToken cancellationToken) =>
        Responder(await gestion.FijarTallasAsync(id, solicitud, cancellationToken));

    /// <summary>Suma los pares al inventario y recalcula el costo promedio de cada talla. Después la compra ya no cambia.</summary>
    [HttpPost("{id:long}/confirmacion")]
    [ProducesResponseType<CompraCompleta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirmar(long id, [FromServices] ConfirmarCompra caso, CancellationToken cancellationToken) =>
        Responder(await caso.EjecutarAsync(id, cancellationToken));

    /// <summary>403 si es una confirmada y falta <c>compras.anular</c>; 409 si ya no están todos sus pares.</summary>
    [HttpPost("{id:long}/anulacion")]
    [ProducesResponseType<CompraCompleta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Anular(long id, [FromServices] AnularCompra caso, CancellationToken cancellationToken) =>
        Responder(await caso.EjecutarAsync(id, cancellationToken));

    private IActionResult Responder(Resultado<CompraCompleta> resultado) =>
        resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
}
