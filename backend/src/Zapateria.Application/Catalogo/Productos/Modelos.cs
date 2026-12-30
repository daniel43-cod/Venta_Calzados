using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Lista de productos. La búsqueda encuentra por parte del nombre, del código o del SKU de una variante,
/// y por código de barras exacto (lo que llega al escanear).
/// </summary>
public sealed record ConsultaProductos(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    long? MarcaId = null,
    long? CategoriaId = null,
    Genero? Genero = null,
    bool? Publicado = null,
    bool? Activo = null) : IConsultaPaginada;

public sealed record Referencia(long Id, string Nombre);

/// <summary>Un producto en la lista: rango de precios de sus variantes activas y su foto principal.</summary>
public sealed record ProductoResumen(
    long Id,
    string Nombre,
    string Codigo,
    Referencia Marca,
    Referencia Categoria,
    Genero Genero,
    decimal? PrecioMinimo,
    decimal? PrecioMaximo,
    int VariantesActivas,
    bool Publicado,
    bool Activo,
    string? MiniaturaUrl);

public sealed record TallaDeVariante(long Id, int Numero);

public sealed record MedidasVariante(decimal? LargoPlantillaCm, decimal? AltoCm, decimal? AnchoCm, string? Descripcion);

public sealed record VarianteDetalle(
    long Id,
    TallaDeVariante Talla,
    string Sku,
    string? CodigoBarras,
    OrigenCodigoBarras? OrigenCodigoBarras,
    decimal Precio,
    int ExistenciaMinima,
    MedidasVariante Medidas,
    bool Activo);

/// <summary>Foto activa del producto, con URLs firmadas que vencen (no se guardan: se piden de nuevo al recargar).</summary>
public sealed record ImagenDetalle(long Id, int Orden, bool EsPrincipal, string MiniaturaUrl, string GrandeUrl);

/// <summary>El producto completo, como lo muestra la pantalla de detalle. Toda operación de edición lo devuelve actualizado.</summary>
public sealed record ProductoDetalle(
    long Id,
    string Nombre,
    string Codigo,
    Referencia Marca,
    Referencia Categoria,
    Genero Genero,
    string? Descripcion,
    decimal PrecioBase,
    decimal? PesoLb,
    bool Publicado,
    DateTime? PublicadoEn,
    bool Activo,
    IReadOnlyList<ImagenDetalle> Imagenes,
    IReadOnlyList<VarianteDetalle> Variantes);

/// <summary>Datos generales de un producto: los mismos al crearlo y al editarlo, con las mismas reglas.</summary>
public interface IDatosGeneralesProducto
{
    string Nombre { get; }
    string Codigo { get; }
    long MarcaId { get; }
    long CategoriaId { get; }
    Genero Genero { get; }
    string? Descripcion { get; }
    decimal PrecioBase { get; }
    decimal? PesoLb { get; }
}

/// <summary>Editar los datos generales de un producto.</summary>
public sealed record SolicitudProducto(
    string Nombre,
    string Codigo,
    long MarcaId,
    long CategoriaId,
    Genero Genero,
    string? Descripcion,
    decimal PrecioBase,
    decimal? PesoLb) : IDatosGeneralesProducto;

/// <summary>
/// Una talla con la que nace el producto y cuántos pares deben quedar antes de avisar que se acaba.
/// El código de barras es el de fábrica si la caja lo trae, o uno interno que se pidió con "Generar" antes de guardar
/// (entonces su origen es <see cref="OrigenCodigoBarras.Generado"/>). Sin código, el sistema genera uno al guardar.
/// Sin origen, un código escrito o escaneado cuenta como de fábrica.
/// </summary>
public sealed record TallaInicial(
    long TallaId, int ExistenciaMinima, string? CodigoBarras = null, OrigenCodigoBarras? OrigenCodigoBarras = null);

/// <summary>Un código interno libre para mostrar en el formulario antes de guardar.</summary>
public sealed record CodigoBarrasGenerado(string Codigo);

/// <summary>
/// Crea el producto completo de una vez: datos generales y sus tallas (al menos una). La foto principal llega aparte,
/// en el mismo formulario. Cada talla toma el precio base; los precios distintos se ajustan después en el detalle.
/// </summary>
public sealed record SolicitudCrearProducto(
    string Nombre,
    string Codigo,
    long MarcaId,
    long CategoriaId,
    Genero Genero,
    string? Descripcion,
    decimal PrecioBase,
    decimal? PesoLb,
    IReadOnlyList<TallaInicial> Tallas) : IDatosGeneralesProducto;

/// <summary>
/// Crea una variante por cada talla elegida, con SKU propuesto.
/// Sin precio, cada una toma el precio base del producto. Con código de barras, todas lo comparten (el de su caja o uno
/// pedido con "Generar"); sin él, el sistema genera uno propio para cada talla.
/// </summary>
public sealed record SolicitudAgregarVariantes(
    IReadOnlyList<long> TallaIds,
    decimal? Precio,
    int ExistenciaMinima,
    string? CodigoBarras = null,
    OrigenCodigoBarras? OrigenCodigoBarras = null);

public sealed record SolicitudVariante(
    string Sku,
    string? CodigoBarras,
    OrigenCodigoBarras? OrigenCodigoBarras,
    decimal Precio,
    int ExistenciaMinima,
    decimal? LargoPlantillaCm,
    decimal? AltoCm,
    decimal? AnchoCm,
    string? DescripcionMedidas);

/// <summary>El mismo precio para varias variantes a la vez (por ejemplo, de la talla 37 a la 42).</summary>
public sealed record SolicitudPrecioVariantes(IReadOnlyList<long> VarianteIds, decimal Precio);

public sealed record SolicitudPublicacion(bool Publicado);

/// <summary>Pedir el código propuesto mientras se escribe el nombre de un producto nuevo.</summary>
public sealed record ConsultaCodigoPropuesto(string? Nombre);

/// <summary>El primer código libre según la regla de iniciales; null si el nombre no permite proponer uno.</summary>
public sealed record CodigoPropuesto(string? Codigo);
