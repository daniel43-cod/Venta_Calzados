using Zapateria.Domain.Common;

namespace Zapateria.Domain.Inventario;

/// <summary>
/// Pares de una talla en la tienda y su costo promedio ponderado (con IVA, lo pagado al proveedor). Nace en 0 con la
/// talla. Solo cambia con estos métodos y cada uno anota su movimiento, que se guarda en la misma transacción
/// (Application/Inventario/TransaccionesInventario). La base además impide que la cantidad baje de cero.
/// </summary>
public sealed class Existencia : Entidad
{
    private readonly List<MovimientoInventario> _movimientosNuevos = [];

    /// <summary>Para EF y para la talla nueva: 0 pares y sin costo hasta la primera compra.</summary>
    internal Existencia()
    {
    }

    public long ProductoVarianteId { get; private set; }
    public int Cantidad { get; private set; }
    public decimal CostoPromedio { get; private set; }

    /// <summary>Tope de pares por ajuste: evita desbordes y errores de dedo enormes.</summary>
    public const int CantidadMaximaPorAjuste = 9_999;

    /// <summary>
    /// Entran pares de una compra: nuevo costo = (pares × costo actual + pares comprados × costo de compra) ÷ total.
    /// Con 0 pares el costo pasa a ser el de la compra.
    /// </summary>
    public void EntrarPorCompra(int cantidad, decimal costoUnitario, long compraId)
    {
        ExigirCantidad(cantidad);
        ExigirCosto(costoUnitario);

        var total = Cantidad + cantidad;
        CostoPromedio = Redondear(((Cantidad * CostoPromedio) + (cantidad * costoUnitario)) / total);
        Anotar(TipoMovimiento.Compra, cantidad, costoUnitario, motivo: null, compraId);
    }

    /// <summary>
    /// Ajuste de inventario con motivo obligatorio. Entrada y salida mueven esa cantidad; el conteo recibe los pares
    /// contados y mueve la diferencia (si coinciden, no hay nada que ajustar). Lo que entra va al costo promedio, que no
    /// cambia; por eso una talla que nunca entró por compra (sin costo) no recibe pares por ajuste (decisión del dueño).
    /// </summary>
    public Resultado Ajustar(TipoAjuste tipo, int cantidad, string motivo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
        var diferencia = tipo switch
        {
            TipoAjuste.Entrada => Exigida(cantidad),
            TipoAjuste.Salida => -Exigida(cantidad),
            TipoAjuste.Conteo => ContadosExigidos(cantidad) - Cantidad,
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Tipo de ajuste desconocido."),
        };

        return diferencia switch
        {
            0 => ErroresInventario.ConteoSinDiferencia,
            > 0 => EntrarAlCostoPromedio(diferencia, motivo),
            _ => Salir(TipoMovimiento.Ajuste, -diferencia, motivo),
        };
    }

    private Resultado EntrarAlCostoPromedio(int cantidad, string motivo)
    {
        if (CostoPromedio == 0)
        {
            return ErroresInventario.SinCosto;
        }

        Anotar(TipoMovimiento.Ajuste, cantidad, CostoPromedio, motivo);
        return Resultado.Exito();
    }

    /// <summary>Salen pares al costo promedio, que no cambia. Si no alcanzan, no cambia nada.</summary>
    public Resultado Salir(TipoMovimiento tipo, int cantidad, string? motivo)
    {
        ExigirCantidad(cantidad);
        if (cantidad > Cantidad)
        {
            return ErroresInventario.ExistenciaInsuficiente(Cantidad);
        }

        Anotar(tipo, -cantidad, CostoPromedio, motivo);
        return Resultado.Exito();
    }

    /// <summary>
    /// Salen los pares de una compra anulada y se quita su costo del promedio:
    /// (pares × costo actual − pares de la compra × su costo) ÷ pares que quedan. Si ya se vendieron y no alcanzan,
    /// no cambia nada (decisión del dueño: no se anula). Si no queda ningún par, o la cuenta no da un costo mayor
    /// que cero (pasa cuando hubo ventas entre medio), el promedio se queda como estaba.
    /// </summary>
    public Resultado RevertirCompra(int cantidad, decimal costoUnitario, long compraId)
    {
        ExigirCantidad(cantidad);
        ExigirCosto(costoUnitario);
        if (cantidad > Cantidad)
        {
            return ErroresInventario.ExistenciaInsuficiente(Cantidad);
        }

        var quedan = Cantidad - cantidad;
        if (quedan > 0)
        {
            var costo = ((Cantidad * CostoPromedio) - (cantidad * costoUnitario)) / quedan;
            CostoPromedio = costo > 0 ? Redondear(costo) : CostoPromedio;
        }

        Anotar(TipoMovimiento.Anulacion, -cantidad, costoUnitario, motivo: null, compraId);
        return Resultado.Exito();
    }

    /// <summary>Los movimientos anotados desde que se cargó, para guardarlos junto con este cambio. Los entrega una vez.</summary>
    public IReadOnlyList<MovimientoInventario> TomarMovimientosNuevos()
    {
        var nuevos = _movimientosNuevos.ToList();
        _movimientosNuevos.Clear();
        return nuevos;
    }

    private void Anotar(TipoMovimiento tipo, int cantidadConSigno, decimal costoUnitario, string? motivo, long? compraId = null)
    {
        Cantidad += cantidadConSigno;
        _movimientosNuevos.Add(new MovimientoInventario(ProductoVarianteId, tipo, cantidadConSigno, costoUnitario, Cantidad, motivo, compraId));
    }

    private static decimal Redondear(decimal monto) => decimal.Round(monto, Dinero.Escala, MidpointRounding.AwayFromZero);

    // Las cantidades y costos llegan ya validados por los casos de uso: un valor así es un error de programación.
    private static void ExigirCantidad(int cantidad) => ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cantidad);

    private static int Exigida(int cantidad)
    {
        ExigirCantidad(cantidad);
        return cantidad;
    }

    private static int ContadosExigidos(int contados)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(contados);
        return contados;
    }

    private static void ExigirCosto(decimal costoUnitario)
    {
        if (!Dinero.EsPrecioValido(costoUnitario))
        {
            throw new ArgumentOutOfRangeException(nameof(costoUnitario), costoUnitario, "El costo debe ser mayor que cero, con 2 decimales.");
        }
    }
}
