using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Inventario;

namespace Zapateria.Tests.Dominio.Inventario;

public class ExistenciaTests
{
    private const long CompraId = 7;

    [Fact]
    public void Nace_en_cero_y_sin_costo_junto_con_la_talla()
    {
        var existencia = ExistenciaNueva();

        Assert.Equal(0, existencia.Cantidad);
        Assert.Equal(0m, existencia.CostoPromedio);
        Assert.Empty(existencia.TomarMovimientosNuevos());
    }

    [Fact]
    public void La_primera_compra_pone_su_costo_como_promedio()
    {
        var existencia = ExistenciaNueva();

        existencia.EntrarPorCompra(5, 80m, CompraId);

        Assert.Equal(5, existencia.Cantidad);
        Assert.Equal(80m, existencia.CostoPromedio);
    }

    [Fact]
    public void Las_compras_siguientes_ponderan_el_costo_por_cantidad()
    {
        var existencia = ExistenciaNueva();
        existencia.EntrarPorCompra(5, 80m, CompraId);

        existencia.EntrarPorCompra(5, 120m, CompraId); // (5 × 80 + 5 × 120) ÷ 10

        Assert.Equal(10, existencia.Cantidad);
        Assert.Equal(100m, existencia.CostoPromedio);
    }

    [Fact]
    public void El_promedio_se_redondea_a_centavos_y_la_mitad_hacia_arriba()
    {
        var existencia = ExistenciaNueva();
        existencia.EntrarPorCompra(1, 100m, CompraId);

        existencia.EntrarPorCompra(2, 100.01m, CompraId); // 300.02 ÷ 3 = 100.00666…
        Assert.Equal(100.01m, existencia.CostoPromedio);

        var otra = ExistenciaNueva();
        otra.EntrarPorCompra(1, 0.01m, CompraId);
        otra.EntrarPorCompra(1, 0.02m, CompraId); // 0.015 → 0.02
        Assert.Equal(0.02m, otra.CostoPromedio);
    }

    [Fact]
    public void Una_salida_resta_pares_al_costo_promedio_sin_cambiarlo()
    {
        var existencia = ConPares(4, 100m);

        var resultado = existencia.Salir(TipoMovimiento.Ajuste, 3, "  Dañados en bodega ");

        Assert.True(resultado.EsExito);
        Assert.Equal(1, existencia.Cantidad);
        Assert.Equal(100m, existencia.CostoPromedio);
        var movimiento = Assert.Single(existencia.TomarMovimientosNuevos());
        Assert.Equal((TipoMovimiento.Ajuste, -3, 100m, 1, "Dañados en bodega"),
            (movimiento.Tipo, movimiento.Cantidad, movimiento.CostoUnitario, movimiento.ExistenciaDespues, movimiento.Motivo));
    }

    [Fact]
    public void No_salen_mas_pares_de_los_que_hay_y_entonces_no_cambia_nada()
    {
        var existencia = ConPares(2, 100m);

        var resultado = existencia.Salir(TipoMovimiento.Ajuste, 3, null);

        Assert.Equal(ErroresInventario.CodigoExistenciaInsuficiente, resultado.Error?.Codigo);
        Assert.Equal("Solo quedan 2 pares de esta talla.", resultado.Error?.Mensaje);
        Assert.Equal(2, existencia.Cantidad);
        Assert.Empty(existencia.TomarMovimientosNuevos());
    }

    [Fact]
    public void Un_ajuste_de_entrada_usa_el_costo_promedio_y_no_lo_cambia()
    {
        var existencia = ConPares(2, 100m);

        Assert.True(existencia.Ajustar(TipoAjuste.Entrada, 3, "Aparecieron en bodega").EsExito);

        Assert.Equal(5, existencia.Cantidad);
        Assert.Equal(100m, existencia.CostoPromedio);
        var movimiento = Assert.Single(existencia.TomarMovimientosNuevos());
        Assert.Equal((3, 100m, 5), (movimiento.Cantidad, movimiento.CostoUnitario, movimiento.ExistenciaDespues));
    }


    [Fact]
    public void Un_ajuste_de_salida_saca_los_pares_con_su_motivo()
    {
        var existencia = ConPares(3, 100m);

        Assert.True(existencia.Ajustar(TipoAjuste.Salida, 1, "Par dañado").EsExito);

        var movimiento = Assert.Single(existencia.TomarMovimientosNuevos());
        Assert.Equal((TipoMovimiento.Ajuste, -1, 2, "Par dañado"), (movimiento.Tipo, movimiento.Cantidad, movimiento.ExistenciaDespues, movimiento.Motivo));
    }

    [Theory]
    [InlineData(5, 2)]
    [InlineData(1, -2)]
    [InlineData(0, -3)]
    public void El_conteo_mueve_la_diferencia_entre_lo_contado_y_la_existencia(int contados, int diferencia)
    {
        var existencia = ConPares(3, 100m);

        Assert.True(existencia.Ajustar(TipoAjuste.Conteo, contados, "Conteo físico").EsExito);

        Assert.Equal(contados, existencia.Cantidad);
        Assert.Equal(100m, existencia.CostoPromedio);
        Assert.Equal(diferencia, Assert.Single(existencia.TomarMovimientosNuevos()).Cantidad);
    }

    [Fact]
    public void Un_conteo_igual_a_la_existencia_no_ajusta_nada()
    {
        var existencia = ConPares(3, 100m);

        var resultado = existencia.Ajustar(TipoAjuste.Conteo, 3, "Conteo físico");

        Assert.Equal(ErroresInventario.ConteoSinDiferencia, resultado.Error);
        Assert.Empty(existencia.TomarMovimientosNuevos());
    }

    [Theory]
    [InlineData(TipoAjuste.Entrada)]
    [InlineData(TipoAjuste.Conteo)]
    public void Una_talla_que_nunca_entro_por_compra_no_recibe_pares_por_ajuste(TipoAjuste tipo)
    {
        var existencia = ExistenciaNueva();

        var resultado = existencia.Ajustar(tipo, 2, "Aparecieron en bodega");

        Assert.Equal(ErroresInventario.SinCosto, resultado.Error);
        Assert.Equal(0, existencia.Cantidad);
        Assert.Empty(existencia.TomarMovimientosNuevos());
    }

    [Fact]
    public void Un_ajuste_de_salida_que_no_alcanza_no_cambia_nada()
    {
        var existencia = ConPares(1, 100m);

        Assert.Equal(ErroresInventario.CodigoExistenciaInsuficiente, existencia.Ajustar(TipoAjuste.Salida, 2, "Dañados").Error?.Codigo);
        Assert.Equal(1, existencia.Cantidad);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_ajuste_sin_motivo_es_un_error_de_programacion(string motivo)
    {
        var existencia = ConPares(3, 100m);

        Assert.Throws<ArgumentException>(() => existencia.Ajustar(TipoAjuste.Salida, 1, motivo));
    }

    [Fact]
    public void Un_conteo_negativo_es_un_error_de_programacion()
    {
        var existencia = ConPares(3, 100m);

        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.Ajustar(TipoAjuste.Conteo, -1, "Conteo físico"));
    }

    [Fact]
    public void Anular_una_compra_saca_sus_pares_y_quita_su_costo_del_promedio()
    {
        var existencia = ExistenciaNueva();
        existencia.EntrarPorCompra(5, 80m, CompraId);
        existencia.EntrarPorCompra(5, 120m, CompraId);
        existencia.TomarMovimientosNuevos();

        var resultado = existencia.RevertirCompra(5, 120m, CompraId); // (10 × 100 − 5 × 120) ÷ 5

        Assert.True(resultado.EsExito);
        Assert.Equal((5, 80m), (existencia.Cantidad, existencia.CostoPromedio));
        var movimiento = Assert.Single(existencia.TomarMovimientosNuevos());
        Assert.Equal((TipoMovimiento.Anulacion, -5, 120m, 5), (movimiento.Tipo, movimiento.Cantidad, movimiento.CostoUnitario, movimiento.ExistenciaDespues));
    }

    [Fact]
    public void No_se_anula_una_compra_cuyos_pares_ya_no_alcanzan()
    {
        var existencia = ConPares(5, 100m);
        existencia.Salir(TipoMovimiento.Ajuste, 2, null);
        existencia.TomarMovimientosNuevos();

        var resultado = existencia.RevertirCompra(5, 100m, CompraId);

        Assert.Equal(ErroresInventario.CodigoExistenciaInsuficiente, resultado.Error?.Codigo);
        Assert.Equal((3, 100m), (existencia.Cantidad, existencia.CostoPromedio));
        Assert.Empty(existencia.TomarMovimientosNuevos());
    }

    [Fact]
    public void Si_la_anulacion_deja_cero_pares_el_promedio_se_queda_como_estaba()
    {
        var existencia = ConPares(5, 100m);

        existencia.RevertirCompra(5, 100m, CompraId);

        Assert.Equal((0, 100m), (existencia.Cantidad, existencia.CostoPromedio));
    }

    [Fact]
    public void Si_la_cuenta_de_la_anulacion_no_da_un_costo_mayor_que_cero_el_promedio_se_queda()
    {
        // 10 pares a 100; salen 4; se anula una compra de 5 a 120: (6 × 100 − 5 × 120) ÷ 1 = 0.
        var existencia = ExistenciaNueva();
        existencia.EntrarPorCompra(5, 80m, CompraId);
        existencia.EntrarPorCompra(5, 120m, CompraId);
        existencia.Salir(TipoMovimiento.Ajuste, 4, null);

        existencia.RevertirCompra(5, 120m, CompraId);

        Assert.Equal((1, 100m), (existencia.Cantidad, existencia.CostoPromedio));
    }

    [Fact]
    public void Cada_cambio_anota_un_movimiento_y_se_entregan_una_sola_vez()
    {
        var existencia = ExistenciaNueva();
        existencia.EntrarPorCompra(3, 90m, CompraId);
        existencia.Salir(TipoMovimiento.Ajuste, 1, null);

        var movimientos = existencia.TomarMovimientosNuevos();

        Assert.Equal([3, -1], movimientos.Select(m => m.Cantidad));
        Assert.Equal([3, 2], movimientos.Select(m => m.ExistenciaDespues));
        Assert.Empty(existencia.TomarMovimientosNuevos());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Una_cantidad_que_no_es_positiva_es_un_error_de_programacion(int cantidad)
    {
        var existencia = ConPares(5, 100m);

        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.EntrarPorCompra(cantidad, 100m, CompraId));
        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.Salir(TipoMovimiento.Ajuste, cantidad, null));
        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.Ajustar(TipoAjuste.Entrada, cantidad, "Motivo"));
        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.Ajustar(TipoAjuste.Salida, cantidad, "Motivo"));
        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.RevertirCompra(cantidad, 100m, CompraId));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.001")]
    public void Un_costo_invalido_es_un_error_de_programacion(string costo)
    {
        var existencia = ExistenciaNueva();

        Assert.Throws<ArgumentOutOfRangeException>(() => existencia.EntrarPorCompra(1, decimal.Parse(costo, System.Globalization.CultureInfo.InvariantCulture), CompraId));
    }

    /// <summary>La existencia de una talla recién creada, como la crea el catálogo.</summary>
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

    private static Existencia ConPares(int cantidad, decimal costo)
    {
        var existencia = ExistenciaNueva();
        existencia.EntrarPorCompra(cantidad, costo, CompraId);
        existencia.TomarMovimientosNuevos();
        return existencia;
    }
}
