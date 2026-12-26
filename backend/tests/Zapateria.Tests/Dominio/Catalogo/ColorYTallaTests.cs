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
    public void La_talla_entra_al_sku_como_su_numero()
    {
        Assert.Equal("40", new Talla(40).CodigoParaSku);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(40, true)]
    [InlineData(60, true)]
    [InlineData(0, false)]
    [InlineData(-3, false)]
    [InlineData(61, false)]
    public void Valida_el_numero_de_la_talla(int numero, bool esperado)
    {
        Assert.Equal(esperado, Talla.NumeroValido(numero));
    }
}
