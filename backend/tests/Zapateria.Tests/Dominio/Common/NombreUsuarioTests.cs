using Zapateria.Domain.Common;

namespace Zapateria.Tests.Dominio.Common;

public class NombreUsuarioTests
{
    [Theory]
    [InlineData("dcoy")]
    [InlineData("ana.lopez")]
    [InlineData("ana_lopez2")]
    [InlineData("abc")]
    [InlineData("abcdefghijklmnopqrstuvwxyz1234")] // 30 caracteres
    [InlineData("  DCoy  ")] // se normaliza: sin espacios a los lados y en minúsculas
    public void Es_valido(string nombreUsuario)
    {
        Assert.True(NombreUsuario.EsValido(nombreUsuario));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("abcdefghijklmnopqrstuvwxyz12345")] // 31 caracteres
    [InlineData("ana lopez")]
    [InlineData("ana-lopez")]
    [InlineData("ana@lopez")]
    [InlineData("josé")]
    [InlineData("ñandu")]
    public void No_es_valido(string? nombreUsuario)
    {
        Assert.False(NombreUsuario.EsValido(nombreUsuario));
    }

    [Fact]
    public void Se_normaliza_sin_espacios_y_en_minusculas()
    {
        Assert.Equal("dcoy", NombreUsuario.Normalizar("  DCoy "));
    }
}
