using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Inventario.Revision;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Revisión del inventario: existencias contra movimientos. Corre sola cada noche; aquí se consulta la última y se pide
/// una nueva. Exige <c>inventario.revisar</c> (solo administración).
/// </summary>
[ApiController]
[Route("api/inventario/revisiones")]
[Produces("application/json")]
[ExigePermiso(Permisos.InventarioRevisar)]
public sealed class RevisionesInventarioController : ControllerBase
{
    [HttpGet("ultima")]
    [ProducesResponseType<EstadoRevisionInventario>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Ultima([FromServices] ConsultaRevisiones consulta, CancellationToken cancellationToken) =>
        Ok(new EstadoRevisionInventario(await consulta.UltimaAsync(cancellationToken)));

    /// <summary>Revisa ahora, sin esperar a la noche. Solo lee el inventario: no corrige nada.</summary>
    [HttpPost]
    [ProducesResponseType<RevisionResumen>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Revisar([FromServices] RevisarInventario caso, CancellationToken cancellationToken)
    {
        var revision = await caso.EjecutarAsync(automatica: false, cancellationToken);
        return CreatedAtAction(nameof(Ultima), revision);
    }
}
