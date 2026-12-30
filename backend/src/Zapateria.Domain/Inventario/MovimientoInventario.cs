using Zapateria.Domain.Common;

namespace Zapateria.Domain.Inventario;

/// <summary>
/// Una entrada o salida de pares de una talla. Es el historial del inventario: nunca se edita ni se borra
/// (la base lo impide con un trigger). Quién lo hizo y cuándo son creado_por y creado_en, obligatorios en esta tabla.
/// Solo lo crea <see cref="Existencia"/>, así no puede haber un movimiento sin su cambio de existencia ni al revés.
/// </summary>
public sealed class MovimientoInventario : Entidad
{
    public const int MotivoLongitudMaxima = 250;

    private MovimientoInventario()
    {
    }

    internal MovimientoInventario(
        long productoVarianteId, TipoMovimiento tipo, int cantidad, decimal costoUnitario, int existenciaDespues, string? motivo, long? compraId)
    {
        CompraId = compraId;
        ProductoVarianteId = productoVarianteId;
        Tipo = tipo;
        Cantidad = cantidad;
        CostoUnitario = costoUnitario;
        ExistenciaDespues = existenciaDespues;
        Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim();
    }

    public long ProductoVarianteId { get; private set; }
    public TipoMovimiento Tipo { get; private set; }

    /// <summary>Con signo: positiva si entran pares, negativa si salen. Nunca cero.</summary>
    public int Cantidad { get; private set; }

    /// <summary>Lo que costó cada par (con IVA): el de la compra, o el costo promedio en ajustes y anulaciones.</summary>
    public decimal CostoUnitario { get; private set; }

    /// <summary>La existencia que quedó: el historial se lee sin sumar y la revisión nocturna compara contra ella.</summary>
    public int ExistenciaDespues { get; private set; }

    public string? Motivo { get; private set; }

    /// <summary>La compra que lo originó (al confirmarla o anularla); vacío en ajustes. Cada documento tiene su propia columna.</summary>
    public long? CompraId { get; private set; }
}
