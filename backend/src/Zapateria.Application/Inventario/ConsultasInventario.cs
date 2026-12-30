using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Comun;
using Zapateria.Application.Usuarios;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Inventario;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Inventario;

/// <summary>
/// Existencias por producto, para la pantalla de Inventario y para el detalle del producto. Una consulta por página
/// (las tallas llegan en la misma proyección, sin N+1).
/// </summary>
public sealed class ExistenciasInventario(IZapateriaDbContext db, ImagenesProducto imagenes, IActorActual actor)
{
    /// <summary>
    /// Se listan los productos activos y los inactivos a los que aún les quedan pares. Los filtros por estado repiten
    /// en SQL la regla de <see cref="ReglaEstadoExistencia"/>, con las mismas tallas visibles que muestra la fila.
    /// </summary>
    public async Task<Pagina<ExistenciasProducto>> ListarAsync(ConsultaInventario consulta, CancellationToken cancellationToken)
    {
        var verCostos = await VerCostosAsync(cancellationToken);
        var productos = db.Productos.AsNoTracking()
            .Where(p => p.Activo || p.Variantes.Any(v => v.Existencia.Cantidad > 0))
            .Buscar(consulta.Busqueda);

        var pagina = await FiltrarPorEstado(productos, consulta.Estado)
            .OrderBy(p => p.Nombre).ThenBy(p => p.Id)
            .Select(AFila)
            .PaginarAsync(consulta, cancellationToken);

        return pagina.Mapear(f => Armar(f, verCostos));
    }

    public async Task<Resultado<ExistenciasProducto>> ObtenerAsync(long productoId, CancellationToken cancellationToken)
    {
        var verCostos = await VerCostosAsync(cancellationToken);
        var fila = await db.Productos.AsNoTracking()
            .Where(p => p.Id == productoId)
            .Select(AFila)
            .SingleOrDefaultAsync(cancellationToken);

        return fila is null ? ErroresProductos.NoEncontrado : Armar(fila, verCostos);
    }

    private static IQueryable<Producto> FiltrarPorEstado(IQueryable<Producto> productos, EstadoExistencia? estado) => estado switch
    {
        EstadoExistencia.Agotado => productos.Where(p => p.Variantes.Any(v => v.Activo && v.Existencia.Cantidad == 0)),
        EstadoExistencia.BajoMinimo => productos.Where(p => p.Variantes.Any(
            v => v.Existencia.Cantidad > 0 && v.Existencia.Cantidad <= v.ExistenciaMinima)),
        EstadoExistencia.Disponible => productos.Where(p => p.Variantes.Any(
            v => v.Existencia.Cantidad > 0 && v.Existencia.Cantidad > v.ExistenciaMinima)),
        _ => productos,
    };

    /// <summary>Tallas visibles: las activas y las inactivas con pares.</summary>
    private static readonly Expression<Func<Producto, FilaProducto>> AFila = p => new FilaProducto(
        p.Id,
        p.Nombre,
        p.Codigo,
        p.Marca.Nombre,
        p.Activo,
        p.Imagenes.Where(i => i.EsPrincipal).Select(i => i.Clave).FirstOrDefault(),
        p.Variantes
            .Where(v => v.Activo || v.Existencia.Cantidad > 0)
            .OrderBy(v => v.Talla.Numero)
            .Select(v => new FilaTalla(
                v.Id, v.Talla.Numero, v.Sku, v.Existencia.Cantidad, v.ExistenciaMinima, v.Activo, v.Existencia.CostoPromedio))
            .ToList());

    private ExistenciasProducto Armar(FilaProducto fila, bool verCostos) => new(
        fila.Id,
        fila.Nombre,
        fila.Codigo,
        fila.Marca,
        fila.Activo,
        fila.ClaveImagen is null ? null : imagenes.Url(fila.ClaveImagen, TamanoImagen.Miniatura),
        fila.Tallas.Sum(t => t.Cantidad),
        fila.Tallas.Select(t => new ExistenciaTalla(
            t.VarianteId,
            t.Talla,
            t.Sku,
            t.Cantidad,
            t.ExistenciaMinima,
            ReglaEstadoExistencia.Calcular(t.Cantidad, t.ExistenciaMinima),
            t.Activa,
            verCostos ? t.CostoPromedio : null)).ToList());

    private async Task<bool> VerCostosAsync(CancellationToken cancellationToken) =>
        (await actor.ObtenerAsync(cancellationToken)).Tiene(Permisos.InventarioVerCostos);

    private sealed record FilaProducto(
        long Id, string Nombre, string Codigo, string Marca, bool Activo, string? ClaveImagen, List<FilaTalla> Tallas);

    private sealed record FilaTalla(
        long VarianteId, int Talla, string Sku, int Cantidad, int ExistenciaMinima, bool Activa, decimal CostoPromedio);
}

/// <summary>Historial de movimientos de una talla, del más reciente al más antiguo (usa el índice variante + fecha).</summary>
public sealed class HistorialMovimientos(IZapateriaDbContext db, IActorActual actor)
{
    public async Task<Resultado<Pagina<MovimientoResumen>>> ListarAsync(
        long varianteId, ConsultaMovimientos consulta, CancellationToken cancellationToken)
    {
        if (!await db.ProductoVariantes.AnyAsync(v => v.Id == varianteId, cancellationToken))
        {
            return ErroresInventario.TallaNoEncontrada;
        }

        var verCostos = (await actor.ObtenerAsync(cancellationToken)).Tiene(Permisos.InventarioVerCostos);
        return await (
                from m in db.MovimientosInventario.AsNoTracking()
                join u in db.Usuarios on m.CreadoPor equals (long?)u.Id
                where m.ProductoVarianteId == varianteId
                orderby m.CreadoEn descending, m.Id descending
                select new MovimientoResumen(
                    m.Id,
                    m.CreadoEn,
                    m.Tipo,
                    m.Cantidad,
                    m.ExistenciaDespues,
                    verCostos ? m.CostoUnitario : null,
                    m.Motivo,
                    u.Nombre + " " + u.Apellido))
            .PaginarAsync(consulta, cancellationToken);
    }
}
