using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Inventario;

/// <summary>
/// La alerta de existencias bajas del Inicio: cuántas tallas hay que reponer y las más urgentes (primero las agotadas,
/// después las de menos pares). Solo cuentan las tallas activas de productos activos: lo desactivado no se repone.
/// </summary>
public sealed class AlertaExistencias(IZapateriaDbContext db, ImagenesProducto imagenes)
{
    /// <summary>Las que caben en la tarjeta del Inicio; las demás se ven en Inventario con su filtro.</summary>
    public const int TallasEnLaAlerta = 5;

    public async Task<ResumenExistenciasBajas> ObtenerAsync(CancellationToken cancellationToken)
    {
        // Repite en SQL la regla de ReglaEstadoExistencia.HayQueReponer.
        var porReponer = db.Productos.AsNoTracking()
            .Where(p => p.Activo)
            .SelectMany(p => p.Variantes
                .Where(v => v.Activo && v.ExistenciaMinima > 0 && v.Existencia.Cantidad <= v.ExistenciaMinima)
                .Select(v => new
                {
                    ProductoId = p.Id,
                    p.Nombre,
                    ClaveImagen = p.Imagenes.Where(i => i.EsPrincipal).Select(i => i.Clave).FirstOrDefault(),
                    VarianteId = v.Id,
                    Talla = v.Talla.Numero,
                    v.Sku,
                    v.Existencia.Cantidad,
                    v.ExistenciaMinima,
                }));

        var agotadas = await porReponer.CountAsync(t => t.Cantidad == 0, cancellationToken);
        var total = await porReponer.CountAsync(cancellationToken);
        var masUrgentes = await porReponer
            .OrderBy(t => t.Cantidad).ThenBy(t => t.Nombre).ThenBy(t => t.Talla)
            .Take(TallasEnLaAlerta)
            .ToListAsync(cancellationToken);

        return new ResumenExistenciasBajas(
            agotadas,
            total - agotadas,
            masUrgentes.Select(t => new TallaPorReponer(
                t.ProductoId,
                t.Nombre,
                t.ClaveImagen is null ? null : imagenes.Url(t.ClaveImagen, TamanoImagen.Miniatura),
                t.VarianteId,
                t.Talla,
                t.Sku,
                t.Cantidad,
                t.ExistenciaMinima,
                ReglaEstadoExistencia.Calcular(t.Cantidad, t.ExistenciaMinima))).ToList());
    }
}
