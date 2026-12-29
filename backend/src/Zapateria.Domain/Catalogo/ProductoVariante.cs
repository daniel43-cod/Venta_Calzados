using Zapateria.Domain.Common;
using Zapateria.Domain.Inventario;

namespace Zapateria.Domain.Catalogo;

/// <summary>Lo que se pide para crear una variante. El SKU ya viene propuesto o editado por la persona.</summary>
public sealed record DatosVariante(
    Talla Talla,
    string Sku,
    string? CodigoBarras,
    OrigenCodigoBarras? OrigenCodigoBarras,
    decimal Precio,
    int ExistenciaMinima,
    Medidas Medidas);

/// <summary>
/// Lo que se compra, se vende y se agota: producto + talla. La talla no cambia después de creada,
/// porque compras, ventas y movimientos apuntan a ella; si se equivocaron, se desactiva y se crea otra.
/// </summary>
public sealed class ProductoVariante : Entidad
{
    private ProductoVariante()
    {
    }

    internal ProductoVariante(DatosVariante datos)
    {
        Talla = datos.Talla;
        TallaId = datos.Talla.Id;
        Activo = true;
        Existencia = new Existencia();
        Actualizar(datos.Sku, datos.CodigoBarras, datos.OrigenCodigoBarras, datos.Precio, datos.ExistenciaMinima, datos.Medidas);
    }

    public long ProductoId { get; private set; }
    public long TallaId { get; private set; }
    public Talla Talla { get; private set; } = null!;
    public string Sku { get; private set; } = string.Empty;
    public string? CodigoBarras { get; private set; }
    public OrigenCodigoBarras? OrigenCodigoBarras { get; private set; }

    /// <summary>Precio de venta con IVA incluido. Cada variante tiene el suyo: algunas tallas cuestan más.</summary>
    public decimal Precio { get; private set; }

    /// <summary>Si la existencia baja de aquí, se avisa (la existencia llega con el módulo de inventario).</summary>
    public int ExistenciaMinima { get; private set; }

    public Medidas Medidas { get; private set; } = Medidas.Ninguna;
    public bool Activo { get; private set; }

    /// <summary>
    /// Pares en la tienda y costo promedio. Nace en 0 con la talla, en el mismo guardado. Solo se carga cuando se pide:
    /// para moverla se bloquea su fila (Application/Inventario/TransaccionesInventario), no se usa esta referencia.
    /// </summary>
    public Existencia Existencia { get; private set; } = null!;

    internal void Actualizar(
        string sku, string? codigoBarras, OrigenCodigoBarras? origen, decimal precio, int existenciaMinima, Medidas medidas)
    {
        Sku = Catalogo.Sku.Normalizar(sku);
        CodigoBarras = Catalogo.CodigoBarras.Normalizar(codigoBarras);
        OrigenCodigoBarras = CodigoBarras is null ? null : origen;
        Precio = precio;
        ExistenciaMinima = existenciaMinima;
        Medidas = medidas with { Descripcion = string.IsNullOrWhiteSpace(medidas.Descripcion) ? null : medidas.Descripcion.Trim() };
    }

    internal void CambiarPrecio(decimal precio) => Precio = precio;

    internal void Activar() => Activo = true;

    internal void Desactivar() => Activo = false;
}
