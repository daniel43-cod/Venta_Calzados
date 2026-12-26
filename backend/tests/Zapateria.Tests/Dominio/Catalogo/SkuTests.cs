using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Dominio.Catalogo;

public class SkuTests
{
    [Fact]
    public void Se_propone_con_codigo_color_y_talla_en_mayusculas()
    {
        Assert.Equal("RX-NEG-40", Sku.Proponer("rx", "neg", "40"));
    }

    [Fact]
    public void Con_talla_us_lleva_el_prefijo_del_sistema()
    {
        var talla = new Talla(SistemaTalla.Us, "7.5", 1);

        Assert.Equal("RX-NEG-US7.5", Sku.Proponer("RX", "NEG", talla.CodigoParaSku));
    }

    [Theory]
    [InlineData("RX-NEG-40")]
    [InlineData("rx-neg-us7.5")]
    [InlineData("A")]
    public void Mayusculas_numeros_punto_y_guion_son_validos(string sku)
    {
        Assert.True(Sku.EsValido(sku));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("RX NEG 40")]
    [InlineData("RX_NEG_40")]
    [InlineData("RX-ÑEG-40")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ12345")] // 31 caracteres
    public void Otros_caracteres_o_largos_no_son_validos(string? sku)
    {
        Assert.False(Sku.EsValido(sku));
    }
}
