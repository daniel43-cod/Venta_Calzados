using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Application.Inventario.Revision;

/// <summary>La última revisión del inventario, con el producto y la talla de cada diferencia.</summary>
public sealed class ConsultaRevisiones(IZapateriaDbContext db)
{
    public async Task<RevisionResumen?> UltimaAsync(CancellationToken cancellationToken)
    {
        // La más reciente es la de id mayor: se ordena por la clave primaria, sin otro índice.
        var revision = await (
                from r in db.RevisionesInventario.AsNoTracking()
                join u in db.Usuarios on r.CreadoPor equals (long?)u.Id into quien
                from u in quien.DefaultIfEmpty()
                orderby r.Id descending
                select new { r.Id, r.CreadoEn, r.Automatica, Usuario = u == null ? null : u.Nombre + " " + u.Apellido, r.TallasRevisadas })
            .FirstOrDefaultAsync(cancellationToken);
        if (revision is null)
        {
            return null;
        }

        var diferencias = await (
                from d in db.DiferenciasInventario.AsNoTracking()
                join v in db.ProductoVariantes on d.ProductoVarianteId equals v.Id
                join p in db.Productos on v.ProductoId equals p.Id
                where d.RevisionInventarioId == revision.Id
                orderby p.Nombre, v.Talla.Numero
                select new DiferenciaResumen(
                    p.Id, p.Nombre, v.Id, v.Talla.Numero, v.Sku, d.Existencia, d.SumaMovimientos, d.UltimaExistenciaDespues))
            .ToListAsync(cancellationToken);

        return new RevisionResumen(
            revision.Id, revision.CreadoEn, revision.Automatica, revision.Usuario, revision.TallasRevisadas, diferencias);
    }

    /// <summary>Cuándo fue la última revisión, para decidir al arrancar si toca revisar ya.</summary>
    public Task<DateTime?> FechaUltimaAsync(CancellationToken cancellationToken) =>
        db.RevisionesInventario.AsNoTracking()
            .OrderByDescending(r => r.Id)
            .Select(r => (DateTime?)r.CreadoEn)
            .FirstOrDefaultAsync(cancellationToken);
}
