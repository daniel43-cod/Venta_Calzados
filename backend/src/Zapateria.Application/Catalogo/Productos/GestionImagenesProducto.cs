using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>Fotos de un producto: agregar, elegir la principal y quitar (se desactiva, el archivo se conserva).</summary>
public sealed class GestionImagenesProducto(IZapateriaDbContext db, ProductosCompletos productos, ImagenesProducto imagenes)
{
    /// <summary>Tope técnico por producto, para no llenar el almacenamiento por error.</summary>
    public const int ImagenesActivasMaximas = 10;

    public async Task<Resultado<ProductoDetalle>> AgregarAsync(
        long productoId, ReadOnlyMemory<byte> archivo, long? colorId, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        if (producto.Imagenes.Count(i => i.Activo) >= ImagenesActivasMaximas)
        {
            return ErroresProductos.DemasiadasImagenes(ImagenesActivasMaximas);
        }

        if (colorId is { } id && !await db.Colores.AnyAsync(c => c.Id == id, cancellationToken))
        {
            return ErroresProductos.ColorInexistente;
        }

        var subida = await imagenes.SubirAsync(archivo, cancellationToken);
        if (!subida.EsExito)
        {
            return subida.Error;
        }

        try
        {
            producto.AgregarImagen(subida.Valor, colorId);
            await db.SaveChangesAsync(cancellationToken);
            return productos.Detalle(producto);
        }
        catch
        {
            await imagenes.EliminarHuerfanaAsync(subida.Valor, CancellationToken.None);
            throw;
        }
    }

    public Task<Resultado<ProductoDetalle>> MarcarPrincipalAsync(long productoId, long imagenId, CancellationToken cancellationToken) =>
        CambiarAsync(productoId, p => p.MarcarImagenPrincipal(imagenId), cancellationToken);

    public Task<Resultado<ProductoDetalle>> QuitarAsync(long productoId, long imagenId, CancellationToken cancellationToken) =>
        CambiarAsync(productoId, p => p.QuitarImagen(imagenId), cancellationToken);

    /// <summary>
    /// Cambios que pueden mover la foto principal. PostgreSQL revisa el índice único "una sola principal" fila por fila,
    /// y EF podría marcar la nueva antes de desmarcar la anterior; por eso, en una transacción, primero se desmarca
    /// la principal guardada y después se guarda el cambio completo.
    /// </summary>
    private async Task<Resultado<ProductoDetalle>> CambiarAsync(
        long productoId, Func<Producto, Resultado> cambio, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        var resultado = cambio(producto);
        if (!resultado.EsExito)
        {
            return resultado.Error;
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.ProductoImagenes
            .Where(i => i.ProductoId == productoId && i.EsPrincipal)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.EsPrincipal, false), cancellationToken);
        var guardado = await productos.GuardarAsync(producto, resultado, cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return guardado;
    }
}
