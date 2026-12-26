using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Dominio.Catalogo;

public class TallaTests
{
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
