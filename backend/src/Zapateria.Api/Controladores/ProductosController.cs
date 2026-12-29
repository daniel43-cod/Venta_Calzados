using Microsoft.AspNetCore.Mvc;
using Zapateria.Api.Comun;
using Zapateria.Api.Seguridad;
using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Comun;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Api.Controladores;

/// <summary>
/// Productos con sus variantes (una por talla) y fotos. Ver exige <c>productos.ver</c>; todo cambio,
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

    /// <summary>
    /// Código propuesto para un producto nuevo según su nombre (iniciales de cada palabra; si está en uso, RX2, RX3…).
    /// Responde <c>codigo: null</c> si el nombre no permite proponer uno: entonces se escribe a mano.
    /// </summary>
    [HttpGet("codigo-propuesto")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<CodigoPropuesto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProponerCodigo(
        [FromQuery] ConsultaCodigoPropuesto consulta, [FromServices] ProponerCodigoProducto caso, CancellationToken cancellationToken) =>
        Ok(await caso.EjecutarAsync(consulta, cancellationToken));

    /// <summary>
    /// Un EAN-13 interno (prefijo 2) libre, para el botón "Generar" al crear un producto. Es POST porque gasta un
    /// número de la secuencia; no queda guardado en ninguna variante hasta que se crea el producto.
    /// </summary>
    [HttpPost("codigos-barras-generados")]
    [ExigePermiso(Permisos.ProductosGestionar)]
    [ProducesResponseType<CodigoBarrasGenerado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GenerarCodigoLibre([FromServices] GestionVariantes caso, CancellationToken cancellationToken)
    {
        var resultado = await caso.GenerarCodigoLibreAsync(cancellationToken);
        return resultado.EsExito ? Ok(resultado.Valor) : this.Problema(resultado.Error);
    }

    [HttpGet("{id:long}")]
    [ExigePermiso(Permisos.ProductosVer)]
    [ProducesResponseType<ProductoDetalle>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, [FromServices] ObtenerProducto caso, CancellationToken cancellationToken) =>
        Responder(await caso.EjecutarAsync(id, cancellationToken));

    /// <summary>Crea el producto completo sin publicar: datos, tallas (tallas[i].tallaId y tallas[i].existenciaMinima) y foto principal (JPEG, PNG o WebP de hasta 10 MB).</summary>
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
        [FromForm] SolicitudCrearProducto solicitud,
        IFormFile? imagen,
        [FromServices] GestionProductos caso,
        CancellationToken cancellationToken)
    {
        var archivo = await ArchivosSubidos.LeerAsync(imagen, cancellationToken);
        var resultado = await caso.CrearAsync(solicitud, archivo, cancellationToken);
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

    /// <summary>Crea una variante por cada talla elegida, con SKU propuesto.</summary>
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

    /// <summary>Agrega una foto (JPEG, PNG o WebP de hasta 10 MB).</summary>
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
        [FromServices] GestionImagenesProducto caso,
        CancellationToken cancellationToken)
    {
        var archivo = await ArchivosSubidos.LeerAsync(imagen, cancellationToken);
        return Responder(await caso.AgregarAsync(id, archivo, cancellationToken));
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
