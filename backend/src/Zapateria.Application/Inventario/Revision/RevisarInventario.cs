using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Inventario.Revision;

/// <summary>
/// Revisa todo el inventario: para cada talla compara sus pares guardados con lo que suman sus movimientos y con lo
/// que dejó el último, y guarda la revisión con las tallas que no cuadran. Es una sola consulta, así que todas las
/// tallas se leen en el mismo instante aunque se esté vendiendo. Solo lee el inventario: no corrige nada.
/// </summary>
public sealed class RevisarInventario(IZapateriaDbContext db, ConsultaRevisiones consultas)
{
    public async Task<RevisionResumen> EjecutarAsync(bool automatica, CancellationToken cancellationToken)
    {
        var tallas = await db.ProductoVariantes.AsNoTracking()
            .Select(v => new CuadreTalla(
                v.Id,
                v.Existencia.Cantidad,
                db.MovimientosInventario.Where(m => m.ProductoVarianteId == v.Id).Sum(m => m.Cantidad),
                // Mismo orden que el historial (usa el índice variante + fecha).
                db.MovimientosInventario
                    .Where(m => m.ProductoVarianteId == v.Id)
                    .OrderByDescending(m => m.CreadoEn).ThenByDescending(m => m.Id)
                    .Select(m => (int?)m.ExistenciaDespues)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        var revision = RevisionInventario.Registrar(tallas, automatica);
        db.RevisionesInventario.Add(revision);
        await db.SaveChangesAsync(cancellationToken);

        return (await consultas.UltimaAsync(cancellationToken))!;
    }
}
