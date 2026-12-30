using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Comun;
using Zapateria.Domain.Compras;

namespace Zapateria.Application.Compras.Registro;

/// <summary>Compras, de la más reciente a la más antigua. Se buscan por número (C-000012 o 12), proveedor o documento. Sin estado, solo borradores y confirmadas: las anuladas se piden con estado=anulada.</summary>
public sealed record ConsultaCompras(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    EstadoCompra? Estado = null) : IConsultaPaginada;

/// <summary>Encabezado al crear el borrador o al corregirlo. El número de documento del proveedor es opcional.</summary>
public sealed record SolicitudCompra(long ProveedorId, DateOnly Fecha, string? NumeroDocumento);

/// <summary>Pares y costo (con IVA) de varias tallas a la vez; cantidad 0 quita la talla del borrador.</summary>
public sealed record SolicitudTallasCompra(IReadOnlyList<SolicitudTallaCompra> Tallas);

public sealed record SolicitudTallaCompra(long VarianteId, int Cantidad, decimal CostoUnitario);

public sealed record CompraResumen(
    long Id,
    string Numero,
    DateOnly Fecha,
    Referencia Proveedor,
    string? NumeroDocumento,
    int Pares,
    decimal Total,
    EstadoCompra Estado) : IConId;

/// <summary>La compra con sus tallas, agrupables por producto en la pantalla.</summary>
public sealed record CompraCompleta(
    long Id,
    string Numero,
    DateOnly Fecha,
    Referencia Proveedor,
    string? NumeroDocumento,
    int Pares,
    decimal Total,
    EstadoCompra Estado,
    DateTime CreadoEn,
    DateTime? ConfirmadaEn,
    DateTime? AnuladaEn,
    IReadOnlyList<LineaCompra> Tallas) : IConId;

/// <summary>
/// Una talla de la compra. El precio de venta va para avisar si el costo lo supera (no se podría vender: nada se vende
/// por debajo del costo).
/// </summary>
public sealed record LineaCompra(
    long VarianteId,
    long ProductoId,
    string Producto,
    string Codigo,
    int Talla,
    string Sku,
    string? UrlMiniatura,
    decimal PrecioVenta,
    int Cantidad,
    decimal CostoUnitario,
    decimal Subtotal);

/// <summary>Búsqueda de tallas para agregar a una compra: la misma de productos (nombre, código, SKU o código de barras).</summary>
public sealed record ConsultaTallasParaCompra(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null) : IConsultaPaginada;

/// <summary>Un producto activo con sus tallas activas, las que se pueden comprar.</summary>
public sealed record ProductoParaCompra(
    long ProductoId, string Nombre, string Codigo, string Marca, string? UrlMiniatura, IReadOnlyList<TallaParaCompra> Tallas);

public sealed record TallaParaCompra(long VarianteId, int Talla, string Sku, string? CodigoBarras, decimal PrecioVenta);
