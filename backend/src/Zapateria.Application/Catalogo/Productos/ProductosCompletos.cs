using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Carga un producto completo para editarlo, guarda sus cambios y lo devuelve como <see cref="ProductoDetalle"/>.
/// Lo comparten los casos de uso de productos, variantes e imágenes.
/// </summary>
public sealed class ProductosCompletos(IZapateriaDbContext db, ImagenesProducto imagenes)
{
    /// <summary>Con seguimiento de cambios, para editarlo. Consultas separadas evitan multiplicar filas variantes × imágenes.</summary>
    public Task<Producto?> CargarAsync(long id, CancellationToken cancellationToken) =>
        db.Productos
            .Include(p => p.Marca)
            .Include(p => p.Categoria)
            .Include(p => p.Variantes).ThenInclude(v => v.Color)
            .Include(p => p.Variantes).ThenInclude(v => v.Talla)
            .Include(p => p.Imagenes)
            .AsSplitQuery()
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <summary>Si el cambio del dominio salió bien, lo guarda y devuelve el producto actualizado; si no, su error.</summary>
    public async Task<Resultado<ProductoDetalle>> GuardarAsync(Producto producto, Resultado cambio, CancellationToken cancellationToken)
    {
        if (!cambio.EsExito)
        {
            return cambio.Error;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Detalle(producto);
    }

    public ProductoDetalle Detalle(Producto p) => new(
        p.Id,
        p.Nombre,
        p.Codigo,
        new Referencia(p.Marca.Id, p.Marca.Nombre),
        new Referencia(p.Categoria.Id, p.Categoria.Nombre),
        p.Genero,
        p.Descripcion,
        p.PrecioBase,
        p.PesoLb,
        p.Publicado,
        p.PublicadoEn,
        p.Activo,
        p.Imagenes.Where(i => i.Activo).OrderBy(i => i.Orden).Select(ImagenDetalle).ToList(),
        p.Variantes.OrderBy(v => v.Color.Nombre).ThenBy(v => v.Talla.Sistema).ThenBy(v => v.Talla.Orden).Select(VarianteDetalle).ToList());

    private ImagenDetalle ImagenDetalle(ProductoImagen i) => new(
        i.Id, i.ColorId, i.Orden, i.EsPrincipal, imagenes.Url(i.Clave, TamanoImagen.Miniatura), imagenes.Url(i.Clave, TamanoImagen.Grande));

    private static VarianteDetalle VarianteDetalle(ProductoVariante v) => new(
        v.Id,
        new ColorDeVariante(v.Color.Id, v.Color.Nombre, v.Color.Hex),
        new TallaDeVariante(v.Talla.Id, v.Talla.Sistema, v.Talla.Valor, v.Talla.Etiqueta, v.Talla.Orden),
        v.Sku,
        v.CodigoBarras,
        v.OrigenCodigoBarras,
        v.Precio,
        v.ExistenciaMinima,
        new MedidasVariante(v.Medidas.LargoPlantillaCm, v.Medidas.AltoCm, v.Medidas.AnchoCm, v.Medidas.Descripcion),
        v.Activo);
}
