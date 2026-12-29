using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Abstracciones;

/// <summary>
/// Bloquea las filas de existencias de unas tallas hasta que termine la transacción en curso (SELECT ... FOR UPDATE),
/// para que dos operaciones no muevan la misma talla a la vez. Lo implementa Infrastructure: es SQL de PostgreSQL.
/// </summary>
public interface IBloqueoExistencias
{
    /// <summary>
    /// Las existencias bloqueadas y leídas de nuevo, en orden de talla (así dos operaciones nunca se bloquean cruzadas).
    /// Exige una transacción abierta. Las tallas que no existan simplemente no vienen.
    /// </summary>
    Task<IReadOnlyList<Existencia>> BloquearAsync(IReadOnlyCollection<long> varianteIds, CancellationToken cancellationToken);
}
