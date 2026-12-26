using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>Crear y editar los datos generales de un producto, publicarlo y activarlo o desactivarlo.</summary>
public sealed class GestionProductos(
    IZapateriaDbContext db, ProductosCompletos productos, ImagenesProducto imagenes, TimeProvider reloj)
{
    /// <summary>
    /// Crea el producto (sin publicar) con su primera foto. La foto se sube antes de guardar;
    /// si después algo falla, se borra para no dejar archivos huérfanos.
    /// </summary>
    public async Task<Resultado<ProductoDetalle>> CrearAsync(
        SolicitudProducto solicitud, ReadOnlyMemory<byte> imagen, long? colorImagenId, CancellationToken cancellationToken)
    {
        var referencias = await ReferenciasAsync(solicitud, exceptoId: null, cancellationToken);
        if (!referencias.EsExito)
        {
            return referencias.Error;
        }

        if (colorImagenId is { } colorId && !await db.Colores.AnyAsync(c => c.Id == colorId, cancellationToken))
        {
            return ErroresProductos.ColorInexistente;
        }

        var subida = await imagenes.SubirAsync(imagen, cancellationToken);
        if (!subida.EsExito)
        {
            return subida.Error;
        }

        try
        {
            var (marca, categoria) = referencias.Valor;
            var creado = Producto.Crear(Datos(solicitud), marca, categoria, subida.Valor, colorImagenId);
            if (!creado.EsExito)
            {
                await imagenes.EliminarHuerfanaAsync(subida.Valor, cancellationToken);
                return creado.Error;
            }

            db.Productos.Add(creado.Valor);
            await db.SaveChangesAsync(cancellationToken);
            return await DetalleAsync(creado.Valor.Id, cancellationToken);
        }
        catch
        {
            await imagenes.EliminarHuerfanaAsync(subida.Valor, CancellationToken.None);
            throw;
        }
    }

    public async Task<Resultado<ProductoDetalle>> ActualizarAsync(long id, SolicitudProducto solicitud, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(id, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        var referencias = await ReferenciasAsync(solicitud, id, cancellationToken);
        if (!referencias.EsExito)
        {
            return referencias.Error;
        }

        var (marca, categoria) = referencias.Valor;
        return await productos.GuardarAsync(producto, producto.ActualizarDatos(Datos(solicitud), marca, categoria), cancellationToken);
    }

    public async Task<Resultado<ProductoDetalle>> CambiarPublicacionAsync(long id, bool publicado, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(id, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        if (!publicado)
        {
            producto.Despublicar();
            return await productos.GuardarAsync(producto, Resultado.Exito(), cancellationToken);
        }

        return await productos.GuardarAsync(producto, producto.Publicar(reloj.GetUtcNow().UtcDateTime), cancellationToken);
    }

    /// <summary>Desactivar también lo quita de la tienda en línea.</summary>
    public async Task<Resultado<ProductoDetalle>> CambiarEstadoAsync(long id, bool activo, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(id, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        if (activo)
        {
            producto.Activar();
        }
        else
        {
            producto.Desactivar();
        }

        return await productos.GuardarAsync(producto, Resultado.Exito(), cancellationToken);
    }

    private static DatosProducto Datos(SolicitudProducto s) =>
        new(s.Nombre, s.Codigo, s.Genero, s.Descripcion, s.PrecioBase, s.PesoLb);

    /// <summary>Marca y categoría deben existir, y el código no puede usarlo otro producto.</summary>
    private async Task<Resultado<(Marca Marca, Categoria Categoria)>> ReferenciasAsync(
        SolicitudProducto solicitud, long? exceptoId, CancellationToken cancellationToken)
    {
        var codigo = Producto.NormalizarCodigo(solicitud.Codigo);
        if (await db.Productos.AnyAsync(p => p.Codigo == codigo && p.Id != exceptoId, cancellationToken))
        {
            return ErroresProductos.CodigoEnUso;
        }

        var marca = await db.Marcas.SingleOrDefaultAsync(m => m.Id == solicitud.MarcaId, cancellationToken);
        if (marca is null)
        {
            return ErroresProductos.MarcaInexistente;
        }

        var categoria = await db.Categorias.SingleOrDefaultAsync(c => c.Id == solicitud.CategoriaId, cancellationToken);
        return categoria is null ? ErroresProductos.CategoriaInexistente : (marca, categoria);
    }

    private async Task<ProductoDetalle> DetalleAsync(long id, CancellationToken cancellationToken) =>
        productos.Detalle((await productos.CargarAsync(id, cancellationToken))!);
}
