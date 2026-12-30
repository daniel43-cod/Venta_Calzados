namespace Zapateria.Domain.Inventario;

/// <summary>Las dos formas de ajustar una talla: sacar o agregar pares, o escribir cuántos se contaron.</summary>
public enum TipoAjuste
{
    /// <summary>Entran pares sin compra (por ejemplo, un par que apareció en bodega).</summary>
    Entrada,

    /// <summary>Salen pares sin venta (dañados, perdidos).</summary>
    Salida,

    /// <summary>Conteo físico: la cantidad es la que se contó y el sistema calcula la diferencia.</summary>
    Conteo,
}
