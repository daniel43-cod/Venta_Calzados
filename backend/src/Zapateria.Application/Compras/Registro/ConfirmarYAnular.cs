using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Inventario;
using Zapateria.Application.Usuarios;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Compras.Registro;

/// <summary>
/// Confirmar una compra: en una sola transacción bloquea la compra y luego las existencias de sus tallas (ese orden
/// evita bloqueos cruzados), suma los pares y recalcula el costo promedio de cada talla.
/// </summary>
public sealed class ConfirmarCompra(
    TransaccionesInventario transacciones, IBloqueoCompras bloqueo, TallasParaCompra tallas, ConsultasCompras consultas, TimeProvider reloj)
{
    public async Task<Resultado<CompraCompleta>> EjecutarAsync(long id, CancellationToken cancellationToken)
    {
        var confirmada = await transacciones.EjecutarAsync<bool>(
            async inventario =>
            {
                var compra = await bloqueo.BloquearAsync(id, cancellationToken);
                if (compra is null)
                {
                    return ErroresCompras.NoEncontrada;
                }

                if (compra.Estado != EstadoCompra.Borrador)
                {
                    return ErroresCompras.NoEsBorrador;
                }

                // Una talla pudo desactivarse después de agregarla al borrador.
                var ids = compra.Detalles.Select(d => d.ProductoVarianteId).ToList();
                if (!await tallas.TodasDisponiblesAsync(ids, cancellationToken))
                {
                    return ErroresCompras.TallaNoDisponible;
                }

                var bloqueadas = await inventario.BloquearAsync(ids, cancellationToken);
                if (bloqueadas.EsFalla)
                {
                    return bloqueadas.Error;
                }

                var resultado = compra.Confirmar(bloqueadas.Valor.De, reloj.GetUtcNow().UtcDateTime);
                return resultado.EsFalla ? resultado.Error : true;
            },
            cancellationToken);

        return confirmada.EsFalla ? confirmada.Error : await consultas.ObtenerAsync(id, cancellationToken);
    }
}

/// <summary>
/// Anular una compra. Un borrador se anula con <c>compras.gestionar</c>; una confirmada exige además
/// <c>compras.anular</c>, porque saca sus pares del inventario. Si ya se vendieron o se sacaron pares, no se anula y se
/// dice qué tallas faltan.
/// </summary>
public sealed class AnularCompra(
    TransaccionesInventario transacciones,
    IBloqueoCompras bloqueo,
    IZapateriaDbContext db,
    IActorActual actor,
    ConsultasCompras consultas,
    TimeProvider reloj)
{
    public async Task<Resultado<CompraCompleta>> EjecutarAsync(long id, CancellationToken cancellationToken)
    {
        var anulada = await transacciones.EjecutarAsync<bool>(
            async inventario =>
            {
                var compra = await bloqueo.BloquearAsync(id, cancellationToken);
                if (compra is null)
                {
                    return ErroresCompras.NoEncontrada;
                }

                if (compra.Estado == EstadoCompra.Confirmada
                    && !(await actor.ObtenerAsync(cancellationToken)).Tiene(Permisos.ComprasAnular))
                {
                    return ErroresCompras.AnularExigePermiso;
                }

                var ids = compra.Estado == EstadoCompra.Confirmada
                    ? compra.Detalles.Select(d => d.ProductoVarianteId).ToList()
                    : [];
                var bloqueadas = await inventario.BloquearAsync(ids, cancellationToken);
                if (bloqueadas.EsFalla)
                {
                    return bloqueadas.Error;
                }

                var faltantes = compra.FaltantesParaAnular(bloqueadas.Valor.De);
                if (faltantes.Count > 0)
                {
                    return ErroresCompras.FaltanPares(await DescribirAsync(faltantes, cancellationToken));
                }

                var resultado = compra.Anular(bloqueadas.Valor.De, reloj.GetUtcNow().UtcDateTime);
                return resultado.EsFalla ? resultado.Error : true;
            },
            cancellationToken);

        return anulada.EsFalla ? anulada.Error : await consultas.ObtenerAsync(id, cancellationToken);
    }

    /// <summary>"Bota Ranchera talla 40 (quedan 1, la compra trajo 3)", en el orden del catálogo.</summary>
    private async Task<IReadOnlyList<string>> DescribirAsync(IReadOnlyList<FaltanteAnulacion> faltantes, CancellationToken cancellationToken)
    {
        var ids = faltantes.Select(f => f.VarianteId).ToList();
        var nombres = await (
                from v in db.ProductoVariantes.AsNoTracking()
                join p in db.Productos on v.ProductoId equals p.Id
                where ids.Contains(v.Id)
                orderby p.Nombre, v.Talla.Numero
                select new { v.Id, Producto = p.Nombre, Talla = v.Talla.Numero })
            .ToListAsync(cancellationToken);

        return nombres
            .Select(n => (n, f: faltantes.Single(f => f.VarianteId == n.Id)))
            .Select(x => $"{x.n.Producto} talla {x.n.Talla} (quedan {x.f.Disponible}, la compra trajo {x.f.Necesarios})")
            .ToList();
    }
}
