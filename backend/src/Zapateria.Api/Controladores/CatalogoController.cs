using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Catalogo.Basicos;
using Zapateria.Application.Comun;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Endpoints comunes de las listas del catálogo: listar exige <c>productos.ver</c> (quien vende o recibe mercadería
/// necesita elegir marca, color o talla); crear, editar y activar/desactivar exigen <c>productos.gestionar</c>.
/// Nada se borra: se desactiva y deja de ofrecerse para productos o variantes nuevos.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class CatalogoController<TConsulta, TSolicitud, TResumen>(IGestionCatalogo<TConsulta, TSolicitud, TResumen> gestion)
    : ControllerBase
    where TResumen : IConId
{
    [HttpGet]
    [ExigePermiso(Permisos.ProductosVer)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Pagina<TResumen>>> Listar([FromQuery] TConsulta consulta, CancellationToken cancellationToken) =>
        Ok(await gestion.ListarAsync(consulta, cancellationToken));

    [HttpPost]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TResumen>> Crear(TSolicitud solicitud, CancellationToken cancellationToken)
    {
        var resultado = await gestion.CrearAsync(solicitud, cancellationToken);
        return resultado.EsExito
            ? Created($"{Request.Path}/{resultado.Valor.Id}", resultado.Valor)
            : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TResumen>> Actualizar(long id, TSolicitud solicitud, CancellationToken cancellationToken)
    {
        var resultado = await gestion.ActualizarAsync(id, solicitud, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}/estado")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TResumen>> CambiarEstado(long id, SolicitudEstado solicitud, CancellationToken cancellationToken)
    {
        var resultado = await gestion.CambiarEstadoAsync(id, solicitud.Activo, cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }
}

[Route("api/marcas")]
public sealed class MarcasController(GestionMarcas gestion)
    : CatalogoController<ConsultaCatalogo, SolicitudNombre, ElementoCatalogo>(gestion);

[Route("api/categorias")]
public sealed class CategoriasController(GestionCategorias gestion)
    : CatalogoController<ConsultaCatalogo, SolicitudNombre, ElementoCatalogo>(gestion);

/// <summary>Colores. Cambiar la abreviatura no renombra los SKU ya creados.</summary>
[Route("api/colores")]
public sealed class ColoresController(GestionColores gestion)
    : CatalogoController<ConsultaCatalogo, SolicitudColor, ColorResumen>(gestion);

/// <summary>Tallas EU y US. Por defecto lista todas (son pocas) ordenadas por sistema y orden.</summary>
[Route("api/tallas")]
public sealed class TallasController(GestionTallas gestion)
    : CatalogoController<ConsultaTallas, SolicitudTalla, TallaResumen>(gestion);
