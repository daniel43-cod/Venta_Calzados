using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Comun;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Productos con sus variantes (color + talla) y fotos. Ver exige <c>productos.ver</c>; todo cambio,
/// incluido publicar en la tienda en línea, exige <c>productos.gestionar</c>. Cada cambio devuelve el producto completo.
/// </summary>
[ApiController]
[Route("api/productos")]
[Produces("application/json")]
public sealed class ProductosController : ControllerBase
{
    [HttpGet]
    [ExigePermiso(Permisos.ProductosVer)]
    [ProducesResponseType<Pagina<ProductoResumen>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] ConsultaProductos consulta, [FromServices] ListarProductos caso, CancellationToken cancellationToken) =>
        Ok(await caso.EjecutarAsync(consulta, cancellationToken));

    [HttpGet("{id:long}")]
    [ExigePermiso(Permisos.ProductosVer)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, [FromServices] ObtenerProducto caso, CancellationToken cancellationToken) =>
        Responder(await caso.EjecutarAsync(id, cancellationToken));

    /// <summary>Crea el producto sin publicar, con su primera foto (JPEG, PNG o WebP de hasta 10 MB).</summary>
    [HttpPost]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ArchivosSubidos.BytesMaximosPeticion)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivosSubidos.BytesMaximosPeticion)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(
        [FromForm] SolicitudProducto solicitud,
        IFormFile? imagen,
        [FromForm] long? colorImagenId,
        [FromServices] GestionProductos caso,
        CancellationToken cancellationToken)
    {
        var archivo = await ArchivosSubidos.LeerAsync(imagen, cancellationToken);
        var resultado = await caso.CrearAsync(solicitud, archivo, colorImagenId, cancellationToken);
        return resultado.EsExito
            ? Created($"/api/productos/{resultado.Valor.Id}", resultado.Valor)
            : this.Problema(resultado.Error);
    }

    [HttpPut("{id:long}")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(
        long id, SolicitudProducto solicitud, [FromServices] GestionProductos caso, CancellationToken cancellationToken) =>
        Responder(await caso.ActualizarAsync(id, solicitud, cancellationToken));

    /// <summary>Publica en la tienda en línea (requiere al menos una variante activa) o la quita.</summary>
    [HttpPut("{id:long}/publicacion")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CambiarPublicacion(
        long id, SolicitudPublicacion solicitud, [FromServices] GestionProductos caso, CancellationToken cancellationToken) =>
        Responder(await caso.CambiarPublicacionAsync(id, solicitud.Publicado, cancellationToken));

    [HttpPut("{id:long}/estado")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        long id, SolicitudEstado solicitud, [FromServices] GestionProductos caso, CancellationToken cancellationToken) =>
        Responder(await caso.CambiarEstadoAsync(id, solicitud.Activo, cancellationToken));

    /// <summary>Crea una variante por cada combinación de color y talla, con SKU propuesto.</summary>
    [HttpPost("{id:long}/variantes")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AgregarVariantes(
        long id, SolicitudAgregarVariantes solicitud, [FromServices] GestionVariantes caso, CancellationToken cancellationToken) =>
        Responder(await caso.AgregarAsync(id, solicitud, cancellationToken));

    /// <summary>El mismo precio para varias variantes (por ejemplo, de la talla 37 a la 42).</summary>
    [HttpPut("{id:long}/variantes/precio")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarPrecioVariantes(
        long id, SolicitudPrecioVariantes solicitud, [FromServices] GestionVariantes caso, CancellationToken cancellationToken) =>
        Responder(await caso.CambiarPrecioAsync(id, solicitud, cancellationToken));

    [HttpPut("{id:long}/variantes/{varianteId:long}")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ActualizarVariante(
        long id, long varianteId, SolicitudVariante solicitud, [FromServices] GestionVariantes caso, CancellationToken cancellationToken) =>
        Responder(await caso.ActualizarAsync(id, varianteId, solicitud, cancellationToken));

    [HttpPut("{id:long}/variantes/{varianteId:long}/estado")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CambiarEstadoVariante(
        long id, long varianteId, SolicitudEstado solicitud, [FromServices] GestionVariantes caso, CancellationToken cancellationToken) =>
        Responder(await caso.CambiarEstadoAsync(id, varianteId, solicitud.Activo, cancellationToken));

    /// <summary>Genera un EAN-13 interno (prefijo 2) para una variante sin código de fábrica.</summary>
    [HttpPost("{id:long}/variantes/{varianteId:long}/codigo-barras-generado")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GenerarCodigoBarras(
        long id, long varianteId, [FromServices] GestionVariantes caso, CancellationToken cancellationToken) =>
        Responder(await caso.GenerarCodigoBarrasAsync(id, varianteId, cancellationToken));

    /// <summary>Agrega una foto (JPEG, PNG o WebP de hasta 10 MB), opcionalmente de un color.</summary>
    [HttpPost("{id:long}/imagenes")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ArchivosSubidos.BytesMaximosPeticion)]
    [RequestFormLimits(MultipartBodyLengthLimit = ArchivosSubidos.BytesMaximosPeticion)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AgregarImagen(
        long id,
        IFormFile? imagen,
        [FromForm] long? colorId,
        [FromServices] GestionImagenesProducto caso,
        CancellationToken cancellationToken)
    {
        var archivo = await ArchivosSubidos.LeerAsync(imagen, cancellationToken);
        return Responder(await caso.AgregarAsync(id, archivo, colorId, cancellationToken));
    }

    [HttpPut("{id:long}/imagenes/{imagenId:long}/principal")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarcarImagenPrincipal(
        long id, long imagenId, [FromServices] GestionImagenesProducto caso, CancellationToken cancellationToken) =>
        Responder(await caso.MarcarPrincipalAsync(id, imagenId, cancellationToken));

    /// <summary>Quita la foto del producto (nunca la última). El registro se conserva desactivado.</summary>
    [HttpDelete("{id:long}/imagenes/{imagenId:long}")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> QuitarImagen(
        long id, long imagenId, [FromServices] GestionImagenesProducto caso, CancellationToken cancellationToken) =>
        Responder(await caso.QuitarAsync(id, imagenId, cancellationToken));

    private IActionResult Responder(Resultado<ProductoDetalle> resultado) =>
        resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
}
