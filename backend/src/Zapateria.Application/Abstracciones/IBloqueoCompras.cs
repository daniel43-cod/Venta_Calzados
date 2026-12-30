using Zapateria.Domain.Compras;

namespace Zapateria.Application.Abstracciones;

/// <summary>
/// Bloquea la fila de una compra (SELECT ... FOR UPDATE) dentro de la transacción abierta y la devuelve con sus líneas
/// y su proveedor, leída después del bloqueo. Así dos personas no confirman, anulan o editan la misma compra a la vez.
/// </summary>
public interface IBloqueoCompras
{
    Task<Compra?> BloquearAsync(long compraId, CancellationToken cancellationToken);
}
