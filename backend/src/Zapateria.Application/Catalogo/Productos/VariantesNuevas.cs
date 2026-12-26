using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Arma las variantes nuevas de un producto, una por talla, con el precio dado y el SKU propuesto (RX-40).
/// Lo usan crear un producto y agregarle tallas después. Dentro del producto, el dominio revisa que no se repitan;
/// aquí se revisa que las tallas existan y que ningún otro producto use ya esos SKU.
/// </summary>
public sealed class VariantesNuevas(IZapateriaDbContext db)
{
    /// <summary>Tope por lote: no puede haber más tallas que los números permitidos.</summary>
    public const int TallasMaximasPorLote = Talla.NumeroMaximo - Talla.NumeroMinimo + 1;

    /// <param name="exceptoProductoId">El producto al que se agregan (sus SKU los revisa el dominio); null si es nuevo.</param>
    public async Task<Resultado<IReadOnlyCollection<DatosVariante>>> ArmarAsync(
        long? exceptoProductoId,
        string codigoProducto,
        decimal precio,
        IReadOnlyCollection<TallaInicial> tallas,
        CancellationToken cancellationToken)
    {
        var ids = tallas.Select(t => t.TallaId).Distinct().ToList();
        var encontradas = await db.Tallas.Where(t => ids.Contains(t.Id)).ToDictionaryAsync(t => t.Id, cancellationToken);
        if (encontradas.Count != ids.Count)
        {
            return ErroresProductos.TallaInexistente;
        }

        var nuevas = tallas
            .DistinctBy(t => t.TallaId)
            .Select(t => (Talla: encontradas[t.TallaId], t.ExistenciaMinima))
            .OrderBy(t => t.Talla.Numero)
            .Select(t => new DatosVariante(
                t.Talla, Sku.Proponer(codigoProducto, t.Talla.CodigoParaSku), null, null, precio, t.ExistenciaMinima, Medidas.Ninguna))
            .ToList();

        var skus = nuevas.Select(n => Sku.Normalizar(n.Sku)).ToList();
        var enOtro = await db.ProductoVariantes
            .Where(v => v.ProductoId != exceptoProductoId && skus.Contains(v.Sku))
            .Select(v => v.Sku)
            .FirstOrDefaultAsync(cancellationToken);
        if (enOtro is not null)
        {
            return ErroresCatalogo.SkuRepetido(enOtro);
        }

        return Resultado<IReadOnlyCollection<DatosVariante>>.Exito(nuevas);
    }
}
