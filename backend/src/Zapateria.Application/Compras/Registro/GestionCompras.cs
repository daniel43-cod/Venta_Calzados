using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Application.Compras.Registro;

/// <summary>
/// Armar el borrador de una compra: encabezado y tallas. Cada cambio a un borrador que ya existe bloquea su fila
/// (<c>FOR UPDATE</c>), para que no se cruce con otra corrección ni con la confirmación.
/// </summary>
public sealed class GestionCompras(
    IZapateriaDbContext db, IBloqueoCompras bloqueo, ConsultasCompras consultas, TallasParaCompra tallas, TimeProvider reloj)
{
    public async Task<Resultado<CompraCompleta>> CrearAsync(SolicitudCompra solicitud, CancellationToken cancellationToken)
    {
        var proveedor = await db.Proveedores.SingleOrDefaultAsync(p => p.Id == solicitud.ProveedorId, cancellationToken);
        if (proveedor is not { Activo: true })
        {
            return ErroresCompras.ProveedorNoDisponible;
        }

        var compra = Compra.Crear(Datos(solicitud), proveedor, Hoy());
        if (compra.EsFalla)
        {
            return compra.Error;
        }

        db.Compras.Add(compra.Valor);
        await db.SaveChangesAsync(cancellationToken);
        return await consultas.ObtenerAsync(compra.Valor.Id, cancellationToken);
    }

    public Task<Resultado<CompraCompleta>> ActualizarEncabezadoAsync(
        long id, SolicitudCompra solicitud, CancellationToken cancellationToken) =>
        CambiarBorradorAsync(
            id,
            async compra =>
            {
                var proveedor = await db.Proveedores.SingleOrDefaultAsync(p => p.Id == solicitud.ProveedorId, cancellationToken);
                return proveedor is null
                    ? ErroresCompras.ProveedorNoDisponible
                    : compra.ActualizarEncabezado(Datos(solicitud), proveedor, Hoy());
            },
            cancellationToken);

    public Task<Resultado<CompraCompleta>> FijarTallasAsync(
        long id, SolicitudTallasCompra solicitud, CancellationToken cancellationToken) =>
        CambiarBorradorAsync(
            id,
            async compra =>
            {
                var agregadas = solicitud.Tallas.Where(t => t.Cantidad > 0).Select(t => t.VarianteId).ToList();
                if (!await tallas.TodasDisponiblesAsync(agregadas, cancellationToken))
                {
                    return ErroresCompras.TallaNoDisponible;
                }

                return compra.FijarDetalles(
                    solicitud.Tallas.Select(t => new DetalleNuevo(t.VarianteId, t.Cantidad, t.CostoUnitario)).ToList());
            },
            cancellationToken);

    private async Task<Resultado<CompraCompleta>> CambiarBorradorAsync(
        long id, Func<Compra, Task<Resultado>> cambio, CancellationToken cancellationToken)
    {
        await using (var transaccion = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            var compra = await bloqueo.BloquearAsync(id, cancellationToken);
            if (compra is null)
            {
                return ErroresCompras.NoEncontrada;
            }

            var resultado = await cambio(compra);
            if (resultado.EsFalla)
            {
                return resultado.Error; // sin confirmar la transacción: no queda nada a medias
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);
        }

        return await consultas.ObtenerAsync(id, cancellationToken);
    }

    private DateOnly Hoy() => HoraGuatemala.Hoy(reloj.GetUtcNow());

    private static DatosCompra Datos(SolicitudCompra solicitud) => new(solicitud.Fecha, solicitud.NumeroDocumento);
}

/// <summary>Solo se compran tallas activas de productos activos.</summary>
public sealed class TallasParaCompra(IZapateriaDbContext db)
{
    public async Task<bool> TodasDisponiblesAsync(IReadOnlyCollection<long> varianteIds, CancellationToken cancellationToken)
    {
        var ids = varianteIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return true;
        }

        var disponibles = await (
                from v in db.ProductoVariantes
                join p in db.Productos on v.ProductoId equals p.Id
                where ids.Contains(v.Id) && v.Activo && p.Activo
                select v.Id)
            .CountAsync(cancellationToken);
        return disponibles == ids.Count;
    }
}
