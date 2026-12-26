using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

public sealed class ListarProductos(IZapateriaDbContext db, ImagenesProducto imagenes)
{
    public async Task<Pagina<ProductoResumen>> EjecutarAsync(ConsultaProductos consulta, CancellationToken cancellationToken)
    {
        var pagina = await Filtrar(consulta)
            .OrderBy(p => p.Nombre).ThenBy(p => p.Id)
            .Select(p => new Fila(
                p.Id,
                p.Nombre,
                p.Codigo,
                new Referencia(p.Marca.Id, p.Marca.Nombre),
                new Referencia(p.Categoria.Id, p.Categoria.Nombre),
                p.Genero,
                p.Variantes.Where(v => v.Activo).Min(v => (decimal?)v.Precio),
                p.Variantes.Where(v => v.Activo).Max(v => (decimal?)v.Precio),
                p.Variantes.Count(v => v.Activo),
                p.Publicado,
                p.Activo,
                p.Imagenes.Where(i => i.EsPrincipal).Select(i => i.Clave).FirstOrDefault()))
            .PaginarAsync(consulta, cancellationToken);

        return pagina.Mapear(f => new ProductoResumen(
            f.Id, f.Nombre, f.Codigo, f.Marca, f.Categoria, f.Genero, f.PrecioMinimo, f.PrecioMaximo, f.VariantesActivas,
            f.Publicado, f.Activo, f.ClaveImagen is null ? null : imagenes.Url(f.ClaveImagen, TamanoImagen.Miniatura)));
    }

    /// <summary>
    /// El nombre se busca sin distinguir mayúsculas (índice trigram sobre lower(nombre)); código y SKU se guardan
    /// en mayúsculas; el código de barras se compara exacto porque llega completo del escáner.
    /// </summary>
    private IQueryable<Producto> Filtrar(ConsultaProductos consulta)
    {
        var productos = db.Productos.AsNoTracking();
        if (consulta.MarcaId is { } marcaId)
        {
            productos = productos.Where(p => p.MarcaId == marcaId);
        }

        if (consulta.CategoriaId is { } categoriaId)
        {
            productos = productos.Where(p => p.CategoriaId == categoriaId);
        }

        if (consulta.Genero is { } genero)
        {
            productos = productos.Where(p => p.Genero == genero);
        }

        if (consulta.Publicado is { } publicado)
        {
            productos = productos.Where(p => p.Publicado == publicado);
        }

        if (consulta.Activo is { } activo)
        {
            productos = productos.Where(p => p.Activo == activo);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            var minusculas = texto.ToLowerInvariant();
            var mayusculas = texto.ToUpperInvariant();
            productos = productos.Where(p =>
                p.Nombre.ToLower().Contains(minusculas)
                || p.Codigo.Contains(mayusculas)
                || p.Variantes.Any(v => v.Sku.Contains(mayusculas) || v.CodigoBarras == texto));
        }

        return productos;
    }

    private sealed record Fila(
        long Id, string Nombre, string Codigo, Referencia Marca, Referencia Categoria, Genero Genero,
        decimal? PrecioMinimo, decimal? PrecioMaximo, int VariantesActivas, bool Publicado, bool Activo, string? ClaveImagen);
}

public sealed class ObtenerProducto(ProductosCompletos productos)
{
    public async Task<Resultado<ProductoDetalle>> EjecutarAsync(long id, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(id, cancellationToken);
        return producto is null ? ErroresProductos.NoEncontrado : productos.Detalle(producto);
    }
}

/// <summary>
/// Propone el código de un producto nuevo (regla en <see cref="CodigoProducto"/>) y revisa en la base cuál está libre.
/// Una sola consulta por la lista de candidatos, que usa el índice único de productos.codigo.
/// </summary>
public sealed class ProponerCodigoProducto(IZapateriaDbContext db)
{
    public async Task<CodigoPropuesto> EjecutarAsync(ConsultaCodigoPropuesto consulta, CancellationToken cancellationToken)
    {
        if (CodigoProducto.ProponerBase(consulta.Nombre) is not { } raiz)
        {
            return new CodigoPropuesto(null);
        }

        var candidatos = CodigoProducto.Candidatos(raiz);
        var usados = (await db.Productos.AsNoTracking()
                .Where(p => candidatos.Contains(p.Codigo))
                .Select(p => p.Codigo)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        return new CodigoPropuesto(candidatos.FirstOrDefault(c => !usados.Contains(c)));
    }
}
