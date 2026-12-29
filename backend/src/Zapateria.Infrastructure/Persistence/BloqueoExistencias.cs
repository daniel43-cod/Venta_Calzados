using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Inventario;

namespace Zapateria.Infrastructure.Persistence;

/// <summary>
/// SELECT ... FOR UPDATE ordenado por talla: la fila queda bloqueada hasta el fin de la transacción, y otra operación
/// sobre la misma talla espera y lee lo que esta dejó. La lista de ids va como parámetro, nunca concatenada.
/// </summary>
internal sealed class BloqueoExistencias(ZapateriaDbContext db) : IBloqueoExistencias
{
    public async Task<IReadOnlyList<Existencia>> BloquearAsync(IReadOnlyCollection<long> varianteIds, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Bloquear existencias exige una transacción abierta; sin ella el bloqueo se suelta al instante.");
        }

        if (varianteIds.Count == 0)
        {
            return [];
        }

        // Una copia ya cargada en el contexto ganaría sobre la fila recién bloqueada: se suelta para leer la de la base.
        foreach (var vieja in db.ChangeTracker.Entries<Existencia>().Where(e => varianteIds.Contains(e.Entity.ProductoVarianteId)).ToList())
        {
            vieja.State = EntityState.Detached;
        }

        var ids = varianteIds.ToArray();
        return await db.Existencias
            .FromSql($"SELECT * FROM existencias WHERE producto_variante_id = ANY({ids}) ORDER BY producto_variante_id FOR UPDATE")
            .ToListAsync(cancellationToken);
    }
}
