using Zapateria.Application.Catalogo.Productos;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Aplicacion.Catalogo;

public class SolicitudCrearProductoValidatorTests
{
    private readonly SolicitudCrearProductoValidator _validador = new();

    [Fact]
    public void Un_producto_con_sus_tallas_es_valido()
    {
        Assert.True(_validador.Validate(Solicitud(new TallaInicial(1, 1), new TallaInicial(2, 0))).IsValid);
    }

    [Fact]
    public void Exige_al_menos_una_talla()
    {
        Assert.Equal(["Tallas"], Campos(Solicitud()));
    }

    [Fact]
    public void Cada_talla_va_una_sola_vez()
    {
        Assert.Equal(["Tallas"], Campos(Solicitud(new TallaInicial(1, 1), new TallaInicial(1, 3))));
    }

    [Fact]
    public void No_acepta_mas_tallas_que_los_numeros_posibles()
    {
        var tallas = Enumerable.Range(1, VariantesNuevas.TallasMaximasPorLote + 1).Select(id => new TallaInicial(id, 1)).ToArray();

        Assert.Equal(["Tallas"], Campos(Solicitud(tallas)));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(10_000, true)]
    [InlineData(10_001, false)]
    public void La_existencia_minima_de_cada_talla_va_de_0_a_10000(int minima, bool esperado)
    {
        var resultado = _validador.Validate(Solicitud(new TallaInicial(1, 1), new TallaInicial(2, minima)));

        Assert.Equal(esperado, resultado.IsValid);
        if (!esperado)
        {
            Assert.Equal("Tallas[1].ExistenciaMinima", Assert.Single(resultado.Errors).PropertyName);
        }
    }

    [Fact]
    public void Los_datos_generales_siguen_las_mismas_reglas_que_al_editar()
    {
        var solicitud = Solicitud(new TallaInicial(1, 1)) with { Codigo = "R X", PrecioBase = 0m };

        Assert.Equal(["Codigo", "PrecioBase"], Campos(solicitud));
    }

    private List<string> Campos(SolicitudCrearProducto solicitud) =>
        [.. _validador.Validate(solicitud).Errors.Select(e => e.PropertyName).Distinct().Order()];

    private static SolicitudCrearProducto Solicitud(params TallaInicial[] tallas) =>
        new("Runner X", "RX", 1, 1, Genero.Unisex, null, 450m, null, tallas);
}
