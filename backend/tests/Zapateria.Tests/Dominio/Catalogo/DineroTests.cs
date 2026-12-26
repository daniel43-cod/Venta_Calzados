using Zapateria.Domain.Common;

namespace Zapateria.Tests.Dominio.Catalogo;

public class DineroTests
{
    [Theory]
    [InlineData("0.01", true)]
    [InlineData("450", true)]
    [InlineData("450.50", true)]
    [InlineData("9999999999.99", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("450.505", false)]
    [InlineData("10000000000", false)]
    public void Un_precio_es_positivo_con_dos_decimales_y_cabe_en_numeric_12_2(string monto, bool esperado)
    {
        Assert.Equal(esperado, Dinero.EsPrecioValido(decimal.Parse(monto, System.Globalization.CultureInfo.InvariantCulture)));
    }
}
