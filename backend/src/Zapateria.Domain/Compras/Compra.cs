using Zapateria.Domain.Common;
using Zapateria.Domain.Inventario;

namespace Zapateria.Domain.Compras;

/// <summary>Encabezado de la compra: proveedor, fecha del documento y su número (opcional).</summary>
public sealed record DatosCompra(DateOnly Fecha, string? NumeroDocumento);

/// <summary>Una talla con sus pares y su costo, tal como se fija en el borrador. Cantidad 0 la quita.</summary>
public sealed record DetalleNuevo(long VarianteId, int Cantidad, decimal CostoUnitario);

/// <summary>Una talla que no tiene los pares que la compra trajo: impide anularla.</summary>
public sealed record FaltanteAnulacion(long VarianteId, int Disponible, int Necesarios);

/// <summary>
/// Compra a un proveedor (C-000001). En borrador se arma y se corrige; al confirmarla suma los pares a cada talla y
/// recalcula su costo promedio; al anularla los saca y revierte el costo. Confirmada o anulada ya no cambia. No se borra.
/// Las líneas de un borrador sí se quitan: todavía no movieron inventario.
/// </summary>
public sealed class Compra : Entidad
{
    public const int NumeroDocumentoLongitudMaxima = 60;
    public const int TallasMaximas = 300;
    public const int CantidadMaximaPorTalla = 9_999;
    public const string PrefijoNumero = "C-";
    private const int DigitosNumero = 6;

    private readonly List<CompraDetalle> _detalles = [];

    private Compra()
    {
    }

    /// <summary>Lo asigna la base (secuencia) al guardar; es el número que ve la persona.</summary>
    public long Numero { get; private set; }
    public long ProveedorId { get; private set; }
    public Proveedor Proveedor { get; private set; } = null!;
    public DateOnly Fecha { get; private set; }
    public string? NumeroDocumento { get; private set; }
    public EstadoCompra Estado { get; private set; }

    /// <summary>Suma de los subtotales, con IVA.</summary>
    public decimal Total { get; private set; }

    public DateTime? ConfirmadaEn { get; private set; }
    public DateTime? AnuladaEn { get; private set; }
    public IReadOnlyCollection<CompraDetalle> Detalles => _detalles;

    public static string FormatearNumero(long numero) => $"{PrefijoNumero}{numero.ToString($"D{DigitosNumero}")}";

    public static Resultado<Compra> Crear(DatosCompra datos, Proveedor proveedor, DateOnly hoy)
    {
        var compra = new Compra { Estado = EstadoCompra.Borrador };
        var encabezado = compra.ActualizarEncabezado(datos, proveedor, hoy);
        return encabezado.EsFalla ? encabezado.Error : compra;
    }

    /// <summary>Un proveedor desactivado no se elige de nuevo, pero el borrador que ya lo tiene puede conservarlo.</summary>
    public Resultado ActualizarEncabezado(DatosCompra datos, Proveedor proveedor, DateOnly hoy)
    {
        if (Estado != EstadoCompra.Borrador)
        {
            return ErroresCompras.NoEsBorrador;
        }

        if (!proveedor.Activo && proveedor.Id != ProveedorId)
        {
            return ErroresCompras.ProveedorNoDisponible;
        }

        if (datos.Fecha > hoy)
        {
            return ErroresCompras.FechaFutura;
        }

        Proveedor = proveedor;
        ProveedorId = proveedor.Id;
        Fecha = datos.Fecha;
        NumeroDocumento = string.IsNullOrWhiteSpace(datos.NumeroDocumento) ? null : datos.NumeroDocumento.Trim();
        return Resultado.Exito();
    }

    /// <summary>
    /// Fija pares y costo de esas tallas: agrega las nuevas, cambia las que ya estaban y quita las que llegan en 0.
    /// Las tallas deben estar disponibles para comprar (lo revisa el caso de uso); cantidades y costos llegan validados.
    /// </summary>
    public Resultado FijarDetalles(IReadOnlyCollection<DetalleNuevo> detalles)
    {
        if (Estado != EstadoCompra.Borrador)
        {
            return ErroresCompras.NoEsBorrador;
        }

        var nuevos = detalles.Count(d => d.Cantidad > 0 && _detalles.All(e => e.ProductoVarianteId != d.VarianteId));
        var quitados = detalles.Count(d => d.Cantidad == 0 && _detalles.Any(e => e.ProductoVarianteId == d.VarianteId));
        if (_detalles.Count + nuevos - quitados > TallasMaximas)
        {
            return ErroresCompras.DemasiadasTallas;
        }

        foreach (var detalle in detalles)
        {
            Fijar(detalle);
        }

        Total = _detalles.Sum(d => d.Subtotal);
        return Total <= Dinero.Maximo ? Resultado.Exito() : ErroresCompras.TotalDemasiadoAlto;
    }

    /// <summary>Suma los pares de cada talla y recalcula su costo promedio; los movimientos quedan ligados a esta compra.</summary>
    public Resultado Confirmar(Func<long, Existencia> existenciaDe, DateTime ahora)
    {
        if (Estado != EstadoCompra.Borrador)
        {
            return ErroresCompras.NoEsBorrador;
        }

        if (_detalles.Count == 0)
        {
            return ErroresCompras.SinTallas;
        }

        foreach (var detalle in _detalles)
        {
            existenciaDe(detalle.ProductoVarianteId).EntrarPorCompra(detalle.Cantidad, detalle.CostoUnitario, Id);
        }

        Estado = EstadoCompra.Confirmada;
        ConfirmadaEn = ahora;
        return Resultado.Exito();
    }

    /// <summary>Las tallas que ya no tienen los pares que trajo esta compra (vacío si se puede anular).</summary>
    public IReadOnlyList<FaltanteAnulacion> FaltantesParaAnular(Func<long, Existencia> existenciaDe) =>
        Estado != EstadoCompra.Confirmada
            ? []
            : _detalles
                .Select(d => new FaltanteAnulacion(d.ProductoVarianteId, existenciaDe(d.ProductoVarianteId).Cantidad, d.Cantidad))
                .Where(f => f.Disponible < f.Necesarios)
                .ToList();

    /// <summary>
    /// Un borrador se anula sin tocar el inventario. Una confirmada saca sus pares y revierte el costo de cada talla;
    /// si a alguna ya no le alcanzan, no cambia nada (el caso de uso dice cuáles con <see cref="FaltantesParaAnular"/>).
    /// </summary>
    public Resultado Anular(Func<long, Existencia> existenciaDe, DateTime ahora)
    {
        if (Estado == EstadoCompra.Anulada)
        {
            return ErroresCompras.YaAnulada;
        }

        if (Estado == EstadoCompra.Confirmada)
        {
            if (FaltantesParaAnular(existenciaDe).Count > 0)
            {
                return Error.Conflicto(ErroresCompras.CodigoFaltanPares, "Ya no están todos los pares de esta compra.");
            }

            foreach (var detalle in _detalles)
            {
                // Ya se comprobó que alcanzan: el resultado no puede fallar.
                existenciaDe(detalle.ProductoVarianteId).RevertirCompra(detalle.Cantidad, detalle.CostoUnitario, Id);
            }
        }

        Estado = EstadoCompra.Anulada;
        AnuladaEn = ahora;
        return Resultado.Exito();
    }

    private void Fijar(DetalleNuevo detalle)
    {
        var existente = _detalles.FirstOrDefault(d => d.ProductoVarianteId == detalle.VarianteId);
        if (detalle.Cantidad == 0)
        {
            if (existente is not null)
            {
                _detalles.Remove(existente);
            }

            return;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(detalle.Cantidad);
        if (!Dinero.EsPrecioValido(detalle.CostoUnitario))
        {
            throw new ArgumentOutOfRangeException(nameof(detalle), detalle.CostoUnitario, "El costo debe ser mayor que cero, con 2 decimales.");
        }

        if (existente is null)
        {
            _detalles.Add(new CompraDetalle(detalle.VarianteId, detalle.Cantidad, detalle.CostoUnitario));
        }
        else
        {
            existente.Cambiar(detalle.Cantidad, detalle.CostoUnitario);
        }
    }
}
