using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Comun;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Application.Compras.Registro;

/// <summary>Lecturas de compras, sin rastreo y con proyecciones (una consulta por página, sin N+1).</summary>
public sealed class ConsultasCompras(IZapateriaDbContext db, ImagenesProducto imagenes)
{
    public async Task<Pagina<CompraResumen>> ListarAsync(ConsultaCompras consulta, CancellationToken cancellationToken)
    {
        var compras = db.Compras.AsNoTracking();
        // Sin estado, solo las vigentes: las anuladas se ven al pedirlas (decisión del dueño).
        compras = consulta.Estado is { } estado
            ? compras.Where(c => c.Estado == estado)
            : compras.Where(c => c.Estado != EstadoCompra.Anulada);

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            var numero = NumeroBuscado(texto);
            compras = compras.Where(c =>
                c.Numero == numero
                || c.Proveedor.Nombre.Contains(texto) // citext: sin distinguir mayúsculas
                || (c.NumeroDocumento != null && c.NumeroDocumento.ToLower().Contains(texto)));
        }

        var pagina = await compras
            .OrderByDescending(c => c.Numero)
            .Select(c => new
            {
                c.Id,
                c.Numero,
                c.Fecha,
                Proveedor = new Referencia(c.ProveedorId, c.Proveedor.Nombre),
                c.NumeroDocumento,
                Pares = c.Detalles.Sum(d => d.Cantidad),
                c.Total,
                c.Estado,
            })
            .PaginarAsync(consulta, cancellationToken);

        return pagina.Mapear(c => new CompraResumen(
            c.Id, Compra.FormatearNumero(c.Numero), c.Fecha, c.Proveedor, c.NumeroDocumento, c.Pares, c.Total, c.Estado));
    }

    public async Task<Resultado<CompraCompleta>> ObtenerAsync(long id, CancellationToken cancellationToken)
    {
        var compra = await db.Compras.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Numero,
                c.Fecha,
                Proveedor = new Referencia(c.ProveedorId, c.Proveedor.Nombre),
                c.NumeroDocumento,
                c.Total,
                c.Estado,
                c.CreadoEn,
                c.ConfirmadaEn,
                c.AnuladaEn,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (compra is null)
        {
            return ErroresCompras.NoEncontrada;
        }

        var lineas = await (
                from d in db.CompraDetalles.AsNoTracking()
                join v in db.ProductoVariantes on d.ProductoVarianteId equals v.Id
                join p in db.Productos on v.ProductoId equals p.Id
                where d.CompraId == id
                orderby p.Nombre, p.Id, v.Talla.Numero
                select new
                {
                    d.ProductoVarianteId,
                    ProductoId = p.Id,
                    p.Nombre,
                    p.Codigo,
                    v.Talla.Numero,
                    v.Sku,
                    ClaveImagen = p.Imagenes.Where(i => i.EsPrincipal).Select(i => i.Clave).FirstOrDefault(),
                    v.Precio,
                    d.Cantidad,
                    d.CostoUnitario,
                    d.Subtotal,
                })
            .ToListAsync(cancellationToken);

        return new CompraCompleta(
            compra.Id,
            Compra.FormatearNumero(compra.Numero),
            compra.Fecha,
            compra.Proveedor,
            compra.NumeroDocumento,
            lineas.Sum(l => l.Cantidad),
            compra.Total,
            compra.Estado,
            compra.CreadoEn,
            compra.ConfirmadaEn,
            compra.AnuladaEn,
            lineas.Select(l => new LineaCompra(
                l.ProductoVarianteId,
                l.ProductoId,
                l.Nombre,
                l.Codigo,
                l.Numero,
                l.Sku,
                l.ClaveImagen is null ? null : imagenes.Url(l.ClaveImagen, TamanoImagen.Miniatura),
                l.Precio,
                l.Cantidad,
                l.CostoUnitario,
                l.Subtotal)).ToList());
    }

    /// <summary>Productos activos con sus tallas activas: lo que se puede agregar a una compra.</summary>
    public async Task<Pagina<ProductoParaCompra>> BuscarTallasAsync(ConsultaTallasParaCompra consulta, CancellationToken cancellationToken)
    {
        var pagina = await db.Productos.AsNoTracking()
            .Where(p => p.Activo && p.Variantes.Any(v => v.Activo))
            .Buscar(consulta.Busqueda)
            .OrderBy(p => p.Nombre).ThenBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Nombre,
                p.Codigo,
                Marca = p.Marca.Nombre,
                ClaveImagen = p.Imagenes.Where(i => i.EsPrincipal).Select(i => i.Clave).FirstOrDefault(),
                Tallas = p.Variantes
                    .Where(v => v.Activo)
                    .OrderBy(v => v.Talla.Numero)
                    .Select(v => new TallaParaCompra(v.Id, v.Talla.Numero, v.Sku, v.CodigoBarras, v.Precio))
                    .ToList(),
            })
            .PaginarAsync(consulta, cancellationToken);

        return pagina.Mapear(p => new ProductoParaCompra(
            p.Id, p.Nombre, p.Codigo, p.Marca, p.ClaveImagen is null ? null : imagenes.Url(p.ClaveImagen, TamanoImagen.Miniatura), p.Tallas));
    }

    /// <summary>"C-000012", "c-12" o "12" buscan la compra 12; cualquier otro texto no coincide con ningún número.</summary>
    private static long NumeroBuscado(string texto)
    {
        var sinPrefijo = texto.StartsWith(Compra.PrefijoNumero, StringComparison.OrdinalIgnoreCase) ? texto[Compra.PrefijoNumero.Length..] : texto;
        return long.TryParse(sinPrefijo, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var numero)
            ? numero
            : 0;
    }
}
