using Zapateria.Domain.Common;

namespace Zapateria.Tests.Dominio.Common;

public class NitTests
{
    [Theory]
    [InlineData("576937-K", "576937K")]
    [InlineData(" 1234567-9 ", "12345679")]
    [InlineData("576 937 k", "576937K")]
    public void Se_guarda_sin_guiones_ni_espacios_y_en_mayusculas(string escrito, string guardado) =>
        Assert.Equal(guardado, Nit.Normalizar(escrito));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Vacio_es_sin_nit(string? escrito) => Assert.Null(Nit.Normalizar(escrito));

    [Theory]
    [InlineData("576937K")] // verificador K
    [InlineData("12345679")]
    [InlineData("1234560")] // verificador 0
    public void Acepta_un_nit_con_su_digito_verificador_correcto(string nit) => Assert.True(Nit.EsValido(nit));

    [Theory]
    [InlineData("576937-K")] // sin normalizar
    [InlineData("5769379")] // verificador equivocado
    [InlineData("12345678")]
    [InlineData("K")]
    [InlineData("12A4567")]
    [InlineData("12345678901234")] // demasiado largo
    [InlineData("CF")]
    public void Rechaza_lo_que_no_es_un_nit_valido(string nit) => Assert.False(Nit.EsValido(nit));
}
