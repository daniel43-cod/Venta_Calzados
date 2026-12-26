using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Variantes (color + talla) de un producto. El SKU y el código de barras son únicos en todo el catálogo:
/// aquí se revisa contra los demás productos; dentro del mismo producto lo revisa el dominio.
/// </summary>
public sealed class GestionVariantes(IZapateriaDbContext db, ProductosCompletos productos, ICorrelativoCodigosBarras correlativo)
{
    /// <summary>Intentos para generar un código libre (alguien pudo escribir a mano uno con prefijo 2).</summary>
    public const int IntentosGenerarCodigo = 5;

    public async Task<Resultado<ProductoDetalle>> AgregarAsync(long productoId, SolicitudAgregarVariantes solicitud, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        var colorIds = solicitud.ColorIds.Distinct().ToList();
        var tallaIds = solicitud.TallaIds.Distinct().ToList();
        var colores = await db.Colores.Where(c => colorIds.Contains(c.Id)).OrderBy(c => c.Nombre).ToListAsync(cancellationToken);
        if (colores.Count != colorIds.Count)
        {
            return ErroresProductos.ColorInexistente;
        }

        var tallas = await db.Tallas.Where(t => tallaIds.Contains(t.Id)).OrderBy(t => t.Sistema).ThenBy(t => t.Orden).ToListAsync(cancellationToken);
        if (tallas.Count != tallaIds.Count)
        {
            return ErroresProductos.TallaInexistente;
        }

        var precio = solicitud.Precio ?? producto.PrecioBase;
        var nuevas = colores
            .SelectMany(_ => tallas, (color, talla) => new DatosVariante(
                color, talla, Sku.Proponer(producto.Codigo, color.Abreviatura, talla.CodigoParaSku),
                null, null, precio, solicitud.ExistenciaMinima, Medidas.Ninguna))
            .ToList();

        var skus = nuevas.Select(n => Sku.Normalizar(n.Sku)).ToList();
        var enOtro = await db.ProductoVariantes
            .Where(v => v.ProductoId != productoId && skus.Contains(v.Sku))
            .Select(v => v.Sku)
            .FirstOrDefaultAsync(cancellationToken);
        if (enOtro is not null)
        {
            return ErroresCatalogo.SkuRepetido(enOtro);
        }

        return await productos.GuardarAsync(producto, producto.AgregarVariantes(nuevas), cancellationToken);
    }

    public async Task<Resultado<ProductoDetalle>> ActualizarAsync(
        long productoId, long varianteId, SolicitudVariante solicitud, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        var sku = Sku.Normalizar(solicitud.Sku);
        var codigo = CodigoBarras.Normalizar(solicitud.CodigoBarras);
        if (await EnUsoAsync(sku, codigo, varianteId, cancellationToken) is { } enUso)
        {
            return enUso;
        }

        var medidas = new Medidas(solicitud.LargoPlantillaCm, solicitud.AltoCm, solicitud.AnchoCm, solicitud.DescripcionMedidas);
        var cambio = producto.ActualizarVariante(
            varianteId, sku, codigo, solicitud.OrigenCodigoBarras, solicitud.Precio, solicitud.ExistenciaMinima, medidas);
        return await productos.GuardarAsync(producto, cambio, cancellationToken);
    }

    public async Task<Resultado<ProductoDetalle>> CambiarPrecioAsync(
        long productoId, SolicitudPrecioVariantes solicitud, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        return producto is null
            ? ErroresProductos.NoEncontrado
            : await productos.GuardarAsync(producto, producto.CambiarPrecio(solicitud.VarianteIds.Distinct().ToList(), solicitud.Precio), cancellationToken);
    }

    public async Task<Resultado<ProductoDetalle>> CambiarEstadoAsync(
        long productoId, long varianteId, bool activo, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        var cambio = activo ? producto.ActivarVariante(varianteId) : producto.DesactivarVariante(varianteId);
        return await productos.GuardarAsync(producto, cambio, cancellationToken);
    }

    /// <summary>
    /// Para calzado sin código de fábrica: arma un EAN-13 interno (prefijo 2) con el siguiente número de la secuencia.
    /// No reemplaza un código que ya tenga la variante, para no perder por error uno de fábrica.
    /// </summary>
    public async Task<Resultado<ProductoDetalle>> GenerarCodigoBarrasAsync(
        long productoId, long varianteId, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        var variante = producto?.Variantes.FirstOrDefault(v => v.Id == varianteId);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        if (variante is null)
        {
            return ErroresCatalogo.VarianteNoEncontrada;
        }

        if (variante.CodigoBarras is not null)
        {
            return ErroresProductos.YaTieneCodigoBarras;
        }

        var codigo = await CodigoLibreAsync(cancellationToken);
        if (codigo is null)
        {
            return ErroresProductos.SinCodigosLibres;
        }

        var cambio = producto.ActualizarVariante(
            varianteId, variante.Sku, codigo, OrigenCodigoBarras.Generado, variante.Precio, variante.ExistenciaMinima, variante.Medidas);
        return await productos.GuardarAsync(producto, cambio, cancellationToken);
    }

    private async Task<string?> CodigoLibreAsync(CancellationToken cancellationToken)
    {
        for (var intento = 0; intento < IntentosGenerarCodigo; intento++)
        {
            var codigo = CodigoBarras.GenerarInterno(await correlativo.SiguienteAsync(cancellationToken));
            if (!await db.ProductoVariantes.AnyAsync(v => v.CodigoBarras == codigo, cancellationToken))
            {
                return codigo;
            }
        }

        return null;
    }

    private async Task<Error?> EnUsoAsync(string sku, string? codigo, long varianteId, CancellationToken cancellationToken)
    {
        if (await db.ProductoVariantes.AnyAsync(v => v.Sku == sku && v.Id != varianteId, cancellationToken))
        {
            return ErroresCatalogo.SkuRepetido(sku);
        }

        return codigo is not null && await db.ProductoVariantes.AnyAsync(v => v.CodigoBarras == codigo && v.Id != varianteId, cancellationToken)
            ? ErroresCatalogo.CodigoBarrasRepetido(codigo)
            : null;
    }
}
