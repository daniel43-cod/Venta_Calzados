using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Dominio.Catalogo;

public class CodigoProductoTests
{
    [Theory]
    [InlineData("Runner Xtreme", "RX")]
    [InlineData("Sandalia Playa Verano", "SPV")]
    [InlineData("  runner   xtreme ", "RX")]
    [InlineData("Tenis Ñandú", "TN")]
    [InlineData("Ávila Éxito", "AE")]
    [InlineData("Runner-X", "RX")]
    [InlineData("Air Max 90", "AM9")]
    [InlineData("Sandalia", "SA")]
    [InlineData("X", "X")]
    [InlineData("Uno Dos Tres Cuatro Cinco Seis Siete Ocho Nueve Diez Once", "UDTCCSSOND")]
    public void Propone_las_iniciales_de_cada_palabra_sin_tildes(string nombre, string esperado)
    {
        Assert.Equal(esperado, CodigoProducto.ProponerBase(nombre));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("¡¿ - !?")]
    public void Sin_letras_ni_numeros_no_propone_nada(string? nombre)
    {
        Assert.Null(CodigoProducto.ProponerBase(nombre));
    }

    [Fact]
    public void Los_candidatos_empiezan_por_la_base_y_siguen_con_numero()
    {
        var candidatos = CodigoProducto.Candidatos("RX");

        Assert.Equal(["RX", "RX2", "RX3"], candidatos.Take(3));
        Assert.Equal(CodigoProducto.CandidatosMaximos, candidatos.Count);
        Assert.Equal(candidatos.Count, candidatos.Distinct().Count());
    }

    [Fact]
    public void Una_base_de_una_letra_no_es_candidata_sola()
    {
        Assert.Equal("X2", CodigoProducto.Candidatos("X")[0]);
    }

    [Fact]
    public void Con_la_base_al_largo_maximo_se_recorta_para_que_quepa_el_numero()
    {
        var candidatos = CodigoProducto.Candidatos("UDTCCSSOND");

        Assert.Equal(["UDTCCSSOND", "UDTCCSSON2"], candidatos.Take(2));
        Assert.Equal("UDTCCSSO10", candidatos[9]);
        Assert.All(candidatos, c => Assert.True(Producto.CodigoValido(c), c));
    }
}
