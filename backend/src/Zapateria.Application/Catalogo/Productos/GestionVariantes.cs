using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Variantes (una por talla) de un producto. El SKU es único en todo el catálogo; el código de barras solo no se repite
/// en otro producto (las tallas de uno pueden compartirlo). Aquí se revisa contra los demás productos; dentro del mismo
/// producto, el SKU lo revisa el dominio.
/// </summary>
public sealed class GestionVariantes(
    IZapateriaDbContext db, ProductosCompletos productos, VariantesNuevas variantesNuevas, CodigosBarrasInternos codigosInternos)
{
    public async Task<Resultado<ProductoDetalle>> AgregarAsync(long productoId, SolicitudAgregarVariantes solicitud, CancellationToken cancellationToken)
    {
        var producto = await productos.CargarAsync(productoId, cancellationToken);
        if (producto is null)
        {
            return ErroresProductos.NoEncontrado;
        }

        var tallas = solicitud.TallaIds
            .Select(id => new TallaInicial(id, solicitud.ExistenciaMinima, solicitud.CodigoBarras, solicitud.OrigenCodigoBarras))
            .ToList();
        var nuevas = await variantesNuevas.ArmarAsync(
            productoId, producto.Codigo, solicitud.Precio ?? producto.PrecioBase, tallas, cancellationToken);
        return nuevas.EsExito
            ? await productos.GuardarAsync(producto, producto.AgregarVariantes(nuevas.Valor), cancellationToken)
            : nuevas.Error;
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
        if (await EnUsoAsync(sku, codigo, productoId, varianteId, cancellationToken) is { } enUso)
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

        var codigo = await codigosInternos.LibreAsync(new HashSet<string>(), cancellationToken);
        if (codigo is null)
        {
            return ErroresProductos.SinCodigosLibres;
        }

        var cambio = producto.ActualizarVariante(
            varianteId, variante.Sku, codigo, OrigenCodigoBarras.Generado, variante.Precio, variante.ExistenciaMinima, variante.Medidas);
        return await productos.GuardarAsync(producto, cambio, cancellationToken);
    }

    /// <summary>
    /// Un código interno libre para el botón "Generar" del formulario, antes de guardar. No se aparta en la base:
    /// la secuencia no lo vuelve a dar, y al guardar se revisa otra vez que nadie lo haya escrito a mano.
    /// Si no se usa (se cancela), ese número simplemente queda sin usar.
    /// </summary>
    public async Task<Resultado<CodigoBarrasGenerado>> GenerarCodigoLibreAsync(CancellationToken cancellationToken) =>
        await codigosInternos.LibreAsync(new HashSet<string>(), cancellationToken) is { } codigo
            ? new CodigoBarrasGenerado(codigo)
            : ErroresProductos.SinCodigosLibres;

    /// <summary>El SKU es único en todo el catálogo; el código de barras solo no se repite en otro producto (sus tallas pueden compartirlo).</summary>
    private async Task<Error?> EnUsoAsync(string sku, string? codigo, long productoId, long varianteId, CancellationToken cancellationToken)
    {
        if (await db.ProductoVariantes.AnyAsync(v => v.Sku == sku && v.Id != varianteId, cancellationToken))
        {
            return ErroresCatalogo.SkuRepetido(sku);
        }

        return codigo is not null && await db.ProductoVariantes.AnyAsync(v => v.CodigoBarras == codigo && v.ProductoId != productoId, cancellationToken)
            ? ErroresCatalogo.CodigoBarrasRepetido(codigo)
            : null;
    }
}
