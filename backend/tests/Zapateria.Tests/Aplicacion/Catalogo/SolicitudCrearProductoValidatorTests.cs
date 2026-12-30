using Zapateria.Application.Catalogo.Productos;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Aplicacion.Catalogo;

public class SolicitudCrearProductoValidatorTests
{
    private readonly SolicitudCrearProductoValidator _validador = new();

    [Fact]
    public void Un_producto_con_sus_tallas_es_valido()
    {
        Assert.True(_validador.Validate(Solicitud(new TallaInicial(1, 1), new TallaInicial(2, 0))).IsValid);
    }

    [Fact]
    public void Exige_al_menos_una_talla()
    {
        Assert.Equal(["Tallas"], Campos(Solicitud()));
    }

    [Fact]
    public void Cada_talla_va_una_sola_vez()
    {
        Assert.Equal(["Tallas"], Campos(Solicitud(new TallaInicial(1, 1), new TallaInicial(1, 3))));
    }

    [Fact]
    public void No_acepta_mas_tallas_que_los_numeros_posibles()
    {
        var tallas = Enumerable.Range(1, VariantesNuevas.TallasMaximasPorLote + 1).Select(id => new TallaInicial(id, 1)).ToArray();

        Assert.Equal(["Tallas"], Campos(Solicitud(tallas)));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(10_000, true)]
    [InlineData(10_001, false)]
    public void La_existencia_minima_de_cada_talla_va_de_0_a_10000(int minima, bool esperado)
    {
        var resultado = _validador.Validate(Solicitud(new TallaInicial(1, 1), new TallaInicial(2, minima)));

        Assert.Equal(esperado, resultado.IsValid);
        if (!esperado)
        {
            Assert.Equal("Tallas[1].ExistenciaMinima", Assert.Single(resultado.Errors).PropertyName);
        }
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("   ", true)]
    [InlineData("7501234567893", true)]
    [InlineData("12345678", true)]
    [InlineData("7501234567890", false)]
    [InlineData("1234567", false)]
    [InlineData("75012345A7893", false)]
    public void El_codigo_de_fabrica_es_opcional_y_si_viene_debe_ser_valido(string? codigo, bool esperado)
    {
        var resultado = _validador.Validate(Solicitud(new TallaInicial(1, 1, codigo)));

        Assert.Equal(esperado, resultado.IsValid);
        if (!esperado)
        {
            Assert.Equal("Tallas[0].CodigoBarras", resultado.Errors[0].PropertyName);
        }
    }

    [Theory]
    [InlineData("2000000000015", OrigenCodigoBarras.Generado, true)]
    [InlineData("4006381333931", OrigenCodigoBarras.Generado, false)]
    [InlineData("4006381333931", OrigenCodigoBarras.Fabricante, true)]
    [InlineData("2000000000015", OrigenCodigoBarras.Fabricante, true)]
    public void Un_codigo_marcado_como_generado_debe_tener_la_forma_de_los_internos(string codigo, OrigenCodigoBarras origen, bool esperado)
    {
        var resultado = _validador.Validate(Solicitud(new TallaInicial(1, 1, codigo, origen)));

        Assert.Equal(esperado, resultado.IsValid);
    }

    [Fact]
    public void Las_tallas_pueden_compartir_el_codigo_de_fabrica_de_su_caja()
    {
        var solicitud = Solicitud(new TallaInicial(1, 1, "7501234567893"), new TallaInicial(2, 1, " 7501234567893"), new TallaInicial(3, 1));

        Assert.True(_validador.Validate(solicitud).IsValid);
    }

    [Fact]
    public void Las_tallas_sin_codigo_de_fabrica_no_cuentan_como_repetidas()
    {
        Assert.True(_validador.Validate(Solicitud(new TallaInicial(1, 1), new TallaInicial(2, 1, ""), new TallaInicial(3, 1))).IsValid);
    }

    [Fact]
    public void Los_datos_generales_siguen_las_mismas_reglas_que_al_editar()
    {
        var solicitud = Solicitud(new TallaInicial(1, 1)) with { Codigo = "R X", PrecioBase = 0m };

        Assert.Equal(["Codigo", "PrecioBase"], Campos(solicitud));
    }

    private List<string> Campos(SolicitudCrearProducto solicitud) =>
        [.. _validador.Validate(solicitud).Errors.Select(e => e.PropertyName).Distinct().Order()];

    private static SolicitudCrearProducto Solicitud(params TallaInicial[] tallas) =>
        new("Runner X", "RX", 1, 1, Genero.Unisex, null, 450m, null, tallas);
}
