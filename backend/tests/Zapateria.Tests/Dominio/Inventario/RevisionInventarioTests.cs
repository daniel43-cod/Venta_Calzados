using Zapateria.Domain.Inventario;

namespace Zapateria.Tests.Dominio.Inventario;

public class RevisionInventarioTests
{
    [Theory]
    [InlineData(5, 5, 5, true)]
    [InlineData(0, 0, null, true)]
    [InlineData(4, 5, 5, false)]   // faltan pares en existencias
    [InlineData(5, 5, 4, false)]   // el último movimiento dejó otra cantidad
    [InlineData(3, 0, null, false)] // pares sin ningún movimiento
    public void Una_talla_cuadra_si_sus_pares_son_la_suma_de_sus_movimientos_y_lo_que_dejo_el_ultimo(
        int existencia, int suma, int? ultimo, bool cuadra) =>
        Assert.Equal(cuadra, new CuadreTalla(1, existencia, suma, ultimo).Cuadra);

    [Fact]
    public void La_revision_cuenta_todas_las_tallas_y_guarda_solo_las_que_no_cuadran()
    {
        var revision = RevisionInventario.Registrar([new CuadreTalla(1, 5, 5, 5), new CuadreTalla(2, 3, 0, null)], automatica: true);

        Assert.Equal((2, true), (revision.TallasRevisadas, revision.Automatica));
        var diferencia = Assert.Single(revision.Diferencias);
        Assert.Equal((2L, 3, 0, (int?)null), (diferencia.ProductoVarianteId, diferencia.Existencia, diferencia.SumaMovimientos, diferencia.UltimaExistenciaDespues));
    }
}
