using Zapateria.Domain.Common;

namespace Zapateria.Tests.Dominio.Common;

public class HoraGuatemalaTests
{
    private static readonly TimeSpan Guatemala = TimeSpan.FromHours(-6);

    [Theory]
    [InlineData("2026-12-30T23:15:00-06:00", "2026-12-31T02:00:00-06:00")] // de noche: la madrugada siguiente
    [InlineData("2026-12-31T01:59:00-06:00", "2026-12-31T02:00:00-06:00")] // antes de las 2: esa misma madrugada
    [InlineData("2026-12-31T02:00:00-06:00", "2027-01-01T02:00:00-06:00")] // justo a las 2: la del día siguiente
    [InlineData("2026-12-31T07:30:00+00:00", "2026-12-31T02:00:00-06:00")] // 7:30 UTC es la 1:30 en Guatemala
    public void La_proxima_revision_es_la_siguiente_vez_que_dan_las_2_en_Guatemala(string ahora, string esperada)
    {
        var siguiente = HoraGuatemala.ProximaHora(DateTimeOffset.Parse(ahora), 2);

        Assert.Equal(DateTimeOffset.Parse(esperada), siguiente);
        Assert.Equal(TimeSpan.Zero, siguiente.Offset);
        Assert.Equal(2, siguiente.ToOffset(Guatemala).Hour);
    }
}
