using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;

namespace Zapateria.Tests.Dominio.Compras;

public class CompraTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 29);
    private static readonly DateTime Ahora = new(2026, 12, 29, 18, 0, 0, DateTimeKind.Utc);

    private readonly Dictionary<long, Existencia> _existencias = new()
    {
        [1] = ExistenciaNueva(),
        [2] = ExistenciaNueva(),
    };

    [Fact]
    public void Nace_en_borrador_sin_tallas_y_sin_documento_vacio()
    {
        var compra = Compra.Crear(new DatosCompra(Hoy, "  "), ProveedorActivo(), Hoy).Valor;

        Assert.Equal((EstadoCompra.Borrador, 0m, null), (compra.Estado, compra.Total, compra.NumeroDocumento));
        Assert.Empty(compra.Detalles);
    }

    [Fact]
    public void El_numero_se_muestra_con_seis_digitos()
    {
        Assert.Equal("C-000012", Compra.FormatearNumero(12));
        Assert.Equal("C-1234567", Compra.FormatearNumero(1_234_567));
    }

    [Fact]
    public void La_fecha_no_puede_ser_posterior_a_hoy()
    {
        var resultado = Compra.Crear(new DatosCompra(Hoy.AddDays(1), null), ProveedorActivo(), Hoy);

        Assert.Equal(ErroresCompras.FechaFutura, resultado.Error);
    }

    [Fact]
    public void No_se_elige_un_proveedor_desactivado()
    {
        var proveedor = ProveedorActivo();
        proveedor.Desactivar();

        Assert.Equal(ErroresCompras.ProveedorNoDisponible, Compra.Crear(new DatosCompra(Hoy, null), proveedor, Hoy).Error);
    }

    [Fact]
    public void El_borrador_conserva_su_proveedor_aunque_lo_hayan_desactivado()
    {
        var proveedor = ProveedorActivo();
        var compra = Compra.Crear(new DatosCompra(Hoy, null), proveedor, Hoy).Valor;
        proveedor.Desactivar();

        var resultado = compra.ActualizarEncabezado(new DatosCompra(Hoy.AddDays(-2), "F-120"), proveedor, Hoy);

        Assert.True(resultado.EsExito);
        Assert.Equal((Hoy.AddDays(-2), "F-120"), (compra.Fecha, compra.NumeroDocumento));
    }

    [Fact]
    public void Fijar_tallas_agrega_cambia_y_quita_y_recalcula_el_total()
    {
        var compra = Borrador();
        compra.FijarDetalles([new DetalleNuevo(1, 3, 150m), new DetalleNuevo(2, 2, 160.50m)]);

        compra.FijarDetalles([new DetalleNuevo(1, 4, 150m), new DetalleNuevo(2, 0, 0m)]);

        var detalle = Assert.Single(compra.Detalles);
        Assert.Equal((1L, 4, 600m), (detalle.ProductoVarianteId, detalle.Cantidad, detalle.Subtotal));
        Assert.Equal(600m, compra.Total);
    }

    [Fact]
    public void Quitar_una_talla_que_no_estaba_no_hace_nada()
    {
        var compra = Borrador();

        Assert.True(compra.FijarDetalles([new DetalleNuevo(9, 0, 0m)]).EsExito);
        Assert.Empty(compra.Detalles);
    }

    [Fact]
    public void No_pasa_del_maximo_de_tallas()
    {
        var compra = Borrador();
        compra.FijarDetalles(Enumerable.Range(1, Compra.TallasMaximas).Select(i => new DetalleNuevo(i, 1, 10m)).ToList());

        var resultado = compra.FijarDetalles([new DetalleNuevo(Compra.TallasMaximas + 1, 1, 10m)]);

        Assert.Equal(ErroresCompras.DemasiadasTallas, resultado.Error);
        // Quitando una a la vez que se agrega otra, sí cabe.
        Assert.True(compra.FijarDetalles([new DetalleNuevo(1, 0, 0m), new DetalleNuevo(Compra.TallasMaximas + 1, 1, 10m)]).EsExito);
    }

    [Fact]
    public void Un_total_que_no_cabe_en_el_sistema_se_rechaza()
    {
        var compra = Borrador();

        var resultado = compra.FijarDetalles(
        [
            new DetalleNuevo(1, Compra.CantidadMaximaPorTalla, Math.Round(Dinero.Maximo / Compra.CantidadMaximaPorTalla, 2)),
            new DetalleNuevo(2, Compra.CantidadMaximaPorTalla, Math.Round(Dinero.Maximo / Compra.CantidadMaximaPorTalla, 2)),
        ]);

        Assert.Equal(ErroresCompras.TotalDemasiadoAlto, resultado.Error);
    }

    [Fact]
    public void Confirmar_suma_los_pares_con_su_costo_y_liga_los_movimientos_a_la_compra()
    {
        var compra = Borrador(id: 15);
        compra.FijarDetalles([new DetalleNuevo(1, 3, 150m), new DetalleNuevo(2, 2, 160m)]);

        var resultado = compra.Confirmar(De, Ahora);

        Assert.True(resultado.EsExito);
        Assert.Equal((EstadoCompra.Confirmada, (DateTime?)Ahora), (compra.Estado, compra.ConfirmadaEn));
        Assert.Equal((3, 150m), (_existencias[1].Cantidad, _existencias[1].CostoPromedio));
        var movimiento = Assert.Single(_existencias[2].TomarMovimientosNuevos());
        Assert.Equal((TipoMovimiento.Compra, 2, (long?)15), (movimiento.Tipo, movimiento.Cantidad, movimiento.CompraId));
    }

    [Fact]
    public void Sin_tallas_no_se_confirma()
    {
        Assert.Equal(ErroresCompras.SinTallas, Borrador().Confirmar(De, Ahora).Error);
    }

    [Fact]
    public void Confirmada_ya_no_cambia()
    {
        var compra = Confirmada();

        Assert.Equal(ErroresCompras.NoEsBorrador, compra.FijarDetalles([new DetalleNuevo(1, 9, 10m)]).Error);
        Assert.Equal(ErroresCompras.NoEsBorrador, compra.ActualizarEncabezado(new DatosCompra(Hoy, null), ProveedorActivo(), Hoy).Error);
        Assert.Equal(ErroresCompras.NoEsBorrador, compra.Confirmar(De, Ahora).Error);
        Assert.Equal(3, _existencias[1].Cantidad); // no entró dos veces
    }

    [Fact]
    public void Anular_un_borrador_no_toca_el_inventario()
    {
        var compra = Borrador();
        compra.FijarDetalles([new DetalleNuevo(1, 3, 150m)]);

        Assert.True(compra.Anular(De, Ahora).EsExito);

        Assert.Equal((EstadoCompra.Anulada, (DateTime?)Ahora), (compra.Estado, compra.AnuladaEn));
        Assert.Empty(_existencias[1].TomarMovimientosNuevos());
    }

    [Fact]
    public void Anular_una_confirmada_saca_sus_pares_y_revierte_el_costo()
    {
        var compra = Confirmada();
        _existencias[1].TomarMovimientosNuevos();

        Assert.True(compra.Anular(De, Ahora).EsExito);

        Assert.Equal(0, _existencias[1].Cantidad);
        var movimiento = Assert.Single(_existencias[1].TomarMovimientosNuevos());
        Assert.Equal((TipoMovimiento.Anulacion, -3, compra.Id), (movimiento.Tipo, movimiento.Cantidad, movimiento.CompraId!.Value));
        Assert.Equal(ErroresCompras.YaAnulada, compra.Anular(De, Ahora).Error);
    }

    [Fact]
    public void Si_ya_no_estan_los_pares_no_se_anula_y_dice_cuales_faltan()
    {
        var compra = Confirmada();
        _existencias[1].Salir(TipoMovimiento.Ajuste, 2, "Par dañado");
        _existencias[1].TomarMovimientosNuevos();

        var faltantes = compra.FaltantesParaAnular(De);
        var resultado = compra.Anular(De, Ahora);

        Assert.Equal([new FaltanteAnulacion(1, 1, 3)], faltantes);
        Assert.Equal(ErroresCompras.CodigoFaltanPares, resultado.Error?.Codigo);
        Assert.Equal((EstadoCompra.Confirmada, 1), (compra.Estado, _existencias[1].Cantidad));
        Assert.Empty(_existencias[1].TomarMovimientosNuevos());
    }

    private Existencia De(long varianteId) => _existencias[varianteId];

    private Compra Confirmada()
    {
        var compra = Borrador(id: 20);
        compra.FijarDetalles([new DetalleNuevo(1, 3, 150m)]);
        compra.Confirmar(De, Ahora);
        return compra;
    }

    private static Compra Borrador(long id = 10)
    {
        var compra = Compra.Crear(new DatosCompra(Hoy, null), ProveedorActivo(), Hoy).Valor;
        compra.Id = id;
        return compra;
    }

    private static Proveedor ProveedorActivo() => new(new DatosProveedor("Distribuidora Central", null, null, null, null)) { Id = 3 };

    private static Existencia ExistenciaNueva()
    {
        var producto = Producto.Crear(
            new DatosProducto("Runner X", "RX", Genero.Unisex, null, 450m, null),
            new Marca("Nike") { Id = 1 },
            new Categoria("Deportivo") { Id = 1 },
            "productos/a").Valor;
        var variantes = producto.AgregarVariantes([new DatosVariante(new Talla(40) { Id = 1 }, "RX-40", null, null, 450m, 1, Medidas.Ninguna)]);
        return Assert.Single(variantes.Valor).Existencia;
    }
}
