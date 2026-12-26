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

public sealed record ColorDeVariante(long Id, string Nombre, string? Hex);

public sealed record TallaDeVariante(long Id, SistemaTalla Sistema, string Valor, string Etiqueta, int Orden);

public sealed record MedidasVariante(decimal? LargoPlantillaCm, decimal? AltoCm, decimal? AnchoCm, string? Descripcion);

public sealed record VarianteDetalle(
    long Id,
    ColorDeVariante Color,
    TallaDeVariante Talla,
    string Sku,
    string? CodigoBarras,
    OrigenCodigoBarras? OrigenCodigoBarras,
    decimal Precio,
    int ExistenciaMinima,
    MedidasVariante Medidas,
    bool Activo);

/// <summary>Foto activa del producto, con URLs firmadas que vencen (no se guardan: se piden de nuevo al recargar).</summary>
public sealed record ImagenDetalle(long Id, long? ColorId, int Orden, bool EsPrincipal, string MiniaturaUrl, string GrandeUrl);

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

/// <summary>Datos generales de un producto, para crearlo (con su primera foto aparte) o editarlo.</summary>
public sealed record SolicitudProducto(
    string Nombre,
    string Codigo,
    long MarcaId,
    long CategoriaId,
    Genero Genero,
    string? Descripcion,
    decimal PrecioBase,
    decimal? PesoLb);

/// <summary>
/// Crea una variante por cada combinación de color y talla elegidos, con SKU propuesto.
/// Sin precio, cada una toma el precio base del producto.
/// </summary>
public sealed record SolicitudAgregarVariantes(
    IReadOnlyList<long> ColorIds,
    IReadOnlyList<long> TallaIds,
    decimal? Precio,
    int ExistenciaMinima);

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
