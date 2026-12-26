using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Dominio.Catalogo;

public class ColorYTallaTests
{
    [Fact]
    public void El_color_normaliza_abreviatura_y_hex()
    {
        var color = new Color("  Negro ", " neg ", " #1a1a1a ");

        Assert.Equal("Negro", color.Nombre);
        Assert.Equal("NEG", color.Abreviatura);
        Assert.Equal("#1A1A1A", color.Hex);
        Assert.True(color.Activo);
    }

    [Fact]
    public void El_hex_es_opcional()
    {
        var color = new Color("Multicolor", "MUL", "   ");

        Assert.Null(color.Hex);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("#a1B2c3", true)]
    [InlineData("a1b2c3", false)]
    [InlineData("#a1b2c", false)]
    [InlineData("#a1b2cg", false)]
    public void Valida_el_hex(string? hex, bool esperado)
    {
        Assert.Equal(esperado, Color.HexValido(hex));
    }

    [Theory]
    [InlineData("NE", true)]
    [InlineData("neg", true)]
    [InlineData("AZ1", true)]
    [InlineData("N", false)]
    [InlineData("NEGRO", false)]
    [InlineData("N-G", false)]
    [InlineData(null, false)]
    public void Valida_la_abreviatura(string? abreviatura, bool esperado)
    {
        Assert.Equal(esperado, Color.AbreviaturaValida(abreviatura));
    }

    [Fact]
    public void La_talla_eu_se_muestra_sola_y_la_us_con_su_sistema()
    {
        var eu = new Talla(SistemaTalla.Eu, "40", 1);
        var us = new Talla(SistemaTalla.Us, "13.5c", 2);

        Assert.Equal("40", eu.Etiqueta);
        Assert.Equal("40", eu.CodigoParaSku);
        Assert.Equal("US 13.5C", us.Etiqueta);
        Assert.Equal("US13.5C", us.CodigoParaSku);
    }

    [Theory]
    [InlineData("40", true)]
    [InlineData("7.5", true)]
    [InlineData("13.5c", true)]
    [InlineData("", false)]
    [InlineData("7,5", false)]
    [InlineData("1234567", false)]
    public void Valida_el_valor_de_la_talla(string valor, bool esperado)
    {
        Assert.Equal(esperado, Talla.ValorValido(valor));
    }
}
