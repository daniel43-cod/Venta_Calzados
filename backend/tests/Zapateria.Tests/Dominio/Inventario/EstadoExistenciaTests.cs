using Zapateria.Domain.Inventario;

namespace Zapateria.Tests.Dominio.Inventario;

public class EstadoExistenciaTests
{
    [Theory]
    [InlineData(0, 2, EstadoExistencia.Agotado)]
    [InlineData(0, 0, EstadoExistencia.Agotado)]
    [InlineData(1, 2, EstadoExistencia.BajoMinimo)]
    [InlineData(2, 2, EstadoExistencia.BajoMinimo)]
    [InlineData(3, 2, EstadoExistencia.Disponible)]
    [InlineData(1, 0, EstadoExistencia.Disponible)]
    public void El_estado_sale_de_los_pares_y_la_existencia_minima(int cantidad, int minimo, EstadoExistencia esperado) =>
        Assert.Equal(esperado, ReglaEstadoExistencia.Calcular(cantidad, minimo));

    [Theory]
    [InlineData(0, 2, true)]
    [InlineData(2, 2, true)]
    [InlineData(3, 2, false)]
    [InlineData(0, 0, false)]
    public void Avisa_de_reponer_lo_agotado_o_bajo_minimo_salvo_con_minimo_cero(int cantidad, int minimo, bool esperado) =>
        Assert.Equal(esperado, ReglaEstadoExistencia.HayQueReponer(cantidad, minimo));
}
