using Zapateria.Application.Comun;
using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Inventario;

/// <summary>
/// Existencias por producto. La búsqueda es la misma de la lista de productos (nombre, código, SKU o código de barras);
/// el estado deja solo los productos con alguna talla en ese estado.
/// </summary>
public sealed record ConsultaInventario(
    int Pagina = 1,
    int TamanoPagina = Paginacion.TamanoPorDefecto,
    string? Busqueda = null,
    EstadoExistencia? Estado = null) : IConsultaPaginada;

/// <summary>
/// Un producto con la existencia de cada talla. Se muestran las tallas activas y las inactivas a las que aún les quedan
/// pares (para no esconder pares que siguen en la tienda).
/// </summary>
public sealed record ExistenciasProducto(
    long ProductoId,
    string Nombre,
    string Codigo,
    string Marca,
    bool Activo,
    string? UrlMiniatura,
    int TotalPares,
    IReadOnlyList<ExistenciaTalla> Tallas);

/// <summary>El costo promedio llega vacío a quien no tiene <c>inventario.ver_costos</c>.</summary>
public sealed record ExistenciaTalla(
    long VarianteId,
    int Talla,
    string Sku,
    int Cantidad,
    int ExistenciaMinima,
    EstadoExistencia Estado,
    bool Activa,
    decimal? CostoPromedio);

/// <summary>Historial de una talla, del más reciente al más antiguo.</summary>
public sealed record ConsultaMovimientos(int Pagina = 1, int TamanoPagina = Paginacion.TamanoPorDefecto) : IConsultaPaginada
{
    string? IConsultaPaginada.Busqueda => null;
}

/// <summary>Un movimiento del historial; el costo llega vacío a quien no tiene <c>inventario.ver_costos</c>.</summary>
public sealed record MovimientoResumen(
    long Id,
    DateTime Fecha,
    TipoMovimiento Tipo,
    int Cantidad,
    int ExistenciaDespues,
    decimal? CostoUnitario,
    string? Motivo,
    string Usuario);

/// <summary>
/// Ajuste de una talla. En entrada y salida la cantidad son los pares que entran o salen; en conteo, los pares que se
/// contaron. El motivo es obligatorio y queda en el historial.
/// </summary>
public sealed record SolicitudAjuste(TipoAjuste Tipo, int Cantidad, string Motivo);

/// <summary>Cómo quedó la talla: pares después del ajuste y cuántos entraron (+) o salieron (−).</summary>
public sealed record AjusteRegistrado(int ExistenciaDespues, int Diferencia);

/// <summary>Alerta del Inicio: cuántas tallas están agotadas o bajo mínimo, y las más urgentes.</summary>
public sealed record ResumenExistenciasBajas(int Agotadas, int BajoMinimo, IReadOnlyList<TallaPorReponer> Tallas);

/// <summary>Una talla que hay que volver a comprar, con lo necesario para mostrarla en la alerta.</summary>
public sealed record TallaPorReponer(
    long ProductoId,
    string Producto,
    string? UrlMiniatura,
    long VarianteId,
    int Talla,
    string Sku,
    int Cantidad,
    int ExistenciaMinima,
    EstadoExistencia Estado);
