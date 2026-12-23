using Zapateria.Domain.Common;

namespace Zapateria.Tests.Dominio.Common;

public class TelefonoTests
{
    [Theory]
    [InlineData("55551234")]
    [InlineData("00000000")]
    public void Ocho_digitos_es_valido(string telefono)
    {
        Assert.True(Telefono.EsValido(telefono));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("5555123")]
    [InlineData("555512345")]
    [InlineData("5555 123")]
    [InlineData("5555-123")]
    [InlineData("5555123a")]
    [InlineData("+5025555")]
    [InlineData("５５５５１２３４")] // dígitos de ancho completo: no son ASCII
    public void Cualquier_otra_cosa_no_es_valida(string? telefono)
    {
        Assert.False(Telefono.EsValido(telefono));
    }
}
