namespace Zapateria.Domain.Inventario;

/// <summary>
/// Por qué cambió la existencia. Venta y devolución se agregan con el punto de venta (Entrega 3).
/// No hay "inventario inicial": lo que ya estaba en la tienda entra como la primera compra (decisión del dueño).
/// </summary>
public enum TipoMovimiento
{
    /// <summary>Entran pares al confirmar una compra; recalcula el costo promedio.</summary>
    Compra,

    /// <summary>Conteo físico, producto dañado u otro motivo; entra o sale al costo promedio, sin cambiarlo.</summary>
    Ajuste,

    /// <summary>Se deshace un documento ya confirmado (por ejemplo, salen los pares de una compra anulada).</summary>
    Anulacion,
}
