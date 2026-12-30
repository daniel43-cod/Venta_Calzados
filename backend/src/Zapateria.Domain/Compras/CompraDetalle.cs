using Zapateria.Domain.Common;

namespace Zapateria.Domain.Compras;

/// <summary>Una talla de la compra: cuántos pares y lo que costó cada uno (con IVA). Una sola línea por talla.</summary>
public sealed class CompraDetalle : Entidad
{
    private CompraDetalle()
    {
    }

    internal CompraDetalle(long productoVarianteId, int cantidad, decimal costoUnitario)
    {
        ProductoVarianteId = productoVarianteId;
        Cambiar(cantidad, costoUnitario);
    }

    public long CompraId { get; private set; }
    public long ProductoVarianteId { get; private set; }
    public int Cantidad { get; private set; }
    public decimal CostoUnitario { get; private set; }

    /// <summary>Cantidad × costo, guardado para sumar el total y los reportes sin recalcular (la base comprueba que cuadre).</summary>
    public decimal Subtotal { get; private set; }

    internal void Cambiar(int cantidad, decimal costoUnitario)
    {
        Cantidad = cantidad;
        CostoUnitario = costoUnitario;
        Subtotal = cantidad * costoUnitario;
    }
}
