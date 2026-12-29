using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Dominio.Catalogo;

public class CodigoBarrasTests
{
    [Fact]
    public void El_interno_es_un_ean13_con_prefijo_2_y_digito_verificador_correcto()
    {
        var codigo = CodigoBarras.GenerarInterno(1);

        Assert.Equal("2000000000015", codigo);
        Assert.True(CodigoBarras.EsEan13Valido(codigo));
    }

    [Theory]
    [InlineData(123_456L)]
    [InlineData(CodigoBarras.CorrelativoMaximo)]
    public void Todo_correlativo_valido_da_un_ean13_valido(long correlativo)
    {
        var codigo = CodigoBarras.GenerarInterno(correlativo);

        Assert.Equal(CodigoBarras.LongitudEan13, codigo.Length);
        Assert.StartsWith("2", codigo);
        Assert.True(CodigoBarras.EsEan13Valido(codigo));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(CodigoBarras.CorrelativoMaximo + 1)]
    public void Un_correlativo_fuera_de_rango_es_un_error_de_programacion(long correlativo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CodigoBarras.GenerarInterno(correlativo));
    }

    [Theory]
    [InlineData("4006381333931", true)] // EAN-13 real
    [InlineData("4006381333932", false)] // último dígito cambiado
    [InlineData("400638133393", false)] // 12 dígitos
    public void Revisa_el_digito_verificador_del_ean13(string codigo, bool esperado)
    {
        Assert.Equal(esperado, CodigoBarras.EsEan13Valido(codigo));
    }

    [Theory]
    [InlineData("12345678")] // EAN-8
    [InlineData("036000291452")] // UPC-A
    [InlineData("4006381333931")] // EAN-13
    [InlineData(" 4006381333931 ")] // con espacios alrededor, se recortan
    public void Acepta_los_formatos_de_fabrica_comunes(string codigo)
    {
        Assert.True(CodigoBarras.EsValido(codigo));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")] // muy corto
    [InlineData("123456789012345")] // muy largo
    [InlineData("40063813A3931")]
    [InlineData("4006381 333931")]
    public void Rechaza_lo_que_no_son_8_a_14_digitos(string? codigo)
    {
        Assert.False(CodigoBarras.EsValido(codigo));
    }

    [Theory]
    [InlineData("2000000000015", true)] // el primero que genera el sistema
    [InlineData(" 2000000000015 ", true)]
    [InlineData("2000000000016", false)] // verificador incorrecto
    [InlineData("4006381333931", false)] // EAN-13 de fábrica
    [InlineData("20000000", false)] // empieza con 2 pero no es EAN-13
    [InlineData(null, false)]
    public void Reconoce_los_codigos_que_genera_el_sistema(string? codigo, bool esperado)
    {
        Assert.Equal(esperado, CodigoBarras.EsInterno(codigo));
    }
}
