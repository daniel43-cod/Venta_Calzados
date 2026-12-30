using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>Búsqueda de productos que comparten la lista de productos y el inventario.</summary>
public static class BusquedaProductos
{
    /// <summary>
    /// El nombre se busca sin distinguir mayúsculas (índice trigram sobre lower(nombre)); código y SKU se guardan
    /// en mayúsculas; el código de barras se compara exacto porque llega completo del escáner.
    /// </summary>
    public static IQueryable<Producto> Buscar(this IQueryable<Producto> productos, string? busqueda)
    {
        if (Paginacion.NormalizarBusqueda(busqueda) is not { } texto)
        {
            return productos;
        }

        var minusculas = texto.ToLowerInvariant();
        var mayusculas = texto.ToUpperInvariant();
        return productos.Where(p =>
            p.Nombre.ToLower().Contains(minusculas)
            || p.Codigo.Contains(mayusculas)
            || p.Variantes.Any(v => v.Sku.Contains(mayusculas) || v.CodigoBarras == texto));
    }
}
