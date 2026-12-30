using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Compras;

namespace Zapateria.Infrastructure.Persistence;

/// <summary>Primero el bloqueo y después la lectura: lo leído ya es lo que dejó la operación anterior.</summary>
internal sealed class BloqueoCompras(ZapateriaDbContext db) : IBloqueoCompras
{
    public async Task<Compra?> BloquearAsync(long compraId, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Bloquear una compra exige una transacción abierta; sin ella el bloqueo se suelta al instante.");
        }

        var bloqueadas = await db.Database
            .SqlQuery<long>($"SELECT id AS \"Value\" FROM compras WHERE id = {compraId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        if (bloqueadas.Count == 0)
        {
            return null;
        }

        return await db.Compras
            .Include(c => c.Detalles)
            .Include(c => c.Proveedor)
            .SingleAsync(c => c.Id == compraId, cancellationToken);
    }
}
