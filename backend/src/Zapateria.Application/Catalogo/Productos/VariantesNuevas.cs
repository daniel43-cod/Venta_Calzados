using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>
/// Arma las variantes nuevas de un producto, una por talla, con el precio dado, el SKU propuesto (RX-40) y su
/// código de barras: el de fábrica si la caja lo trae, o uno interno generado (decisión del dueño: cada talla
/// lleva su propio código, para saber qué talla se vendió). Lo usan crear un producto y agregarle tallas después.
/// Dentro del producto, el dominio revisa que no se repitan; aquí se revisa que las tallas existan y que ningún
/// otro producto use ya esos SKU o códigos.
/// </summary>
public sealed class VariantesNuevas(IZapateriaDbContext db, CodigosBarrasInternos codigosInternos)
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

        var pedidas = tallas
            .DistinctBy(t => t.TallaId)
            .Select(t => (
                Talla: encontradas[t.TallaId],
                t.ExistenciaMinima,
                Traido: CodigoBarras.Normalizar(t.CodigoBarras),
                Origen: t.OrigenCodigoBarras ?? OrigenCodigoBarras.Fabricante))
            .OrderBy(t => t.Talla.Numero)
            .ToList();

        if (await SkuEnOtroProductoAsync(exceptoProductoId, codigoProducto, pedidas.Select(p => p.Talla), cancellationToken) is { } sku)
        {
            return ErroresCatalogo.SkuRepetido(sku);
        }

        // Los que llegan escritos: de fábrica o generados con "Generar" antes de guardar (aún no están en la base).
        var traidos = pedidas.Select(p => p.Traido).OfType<string>().ToHashSet();
        if (await CodigoEnOtroProductoAsync(exceptoProductoId, traidos, cancellationToken) is { } enUso)
        {
            return ErroresCatalogo.CodigoBarrasRepetido(enUso);
        }

        // Al final, para no gastar números de la secuencia si algo de lo anterior falla.
        var nuevas = new List<DatosVariante>(pedidas.Count);
        var apartados = new HashSet<string>(traidos);
        foreach (var (talla, existenciaMinima, traido, origenTraido) in pedidas)
        {
            var codigo = traido ?? await codigosInternos.LibreAsync(apartados, cancellationToken);
            if (codigo is null)
            {
                return ErroresProductos.SinCodigosLibres;
            }

            apartados.Add(codigo);
            var origen = traido is null ? OrigenCodigoBarras.Generado : origenTraido;
            nuevas.Add(new DatosVariante(
                talla, Sku.Proponer(codigoProducto, talla.CodigoParaSku), codigo, origen, precio, existenciaMinima, Medidas.Ninguna));
        }

        return Resultado<IReadOnlyCollection<DatosVariante>>.Exito(nuevas);
    }

    private async Task<string?> SkuEnOtroProductoAsync(
        long? exceptoProductoId, string codigoProducto, IEnumerable<Talla> tallas, CancellationToken cancellationToken)
    {
        var skus = tallas.Select(t => Sku.Normalizar(Sku.Proponer(codigoProducto, t.CodigoParaSku))).ToList();
        return await db.ProductoVariantes
            .Where(v => v.ProductoId != exceptoProductoId && skus.Contains(v.Sku))
            .Select(v => v.Sku)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Un código de fábrica no puede estar ya en ninguna variante, ni de este producto ni de otro.</summary>
    /// <summary>Las tallas de un mismo producto pueden compartir el código de su caja; dos productos, nunca (decisión del dueño).</summary>
    private async Task<string?> CodigoEnOtroProductoAsync(long? productoId, IReadOnlySet<string> codigos, CancellationToken cancellationToken) =>
        codigos.Count == 0
            ? null
            : await db.ProductoVariantes
                .Where(v => v.CodigoBarras != null && codigos.Contains(v.CodigoBarras) && v.ProductoId != productoId)
                .Select(v => v.CodigoBarras)
                .FirstOrDefaultAsync(cancellationToken);
}
