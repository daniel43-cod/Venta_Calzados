using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Dominio.Seguridad;

public class TokenRefrescoTests
{
    private static readonly DateTime Ahora = new(2026, 12, 23, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Esta_vigente_hasta_que_expira()
    {
        var token = TokenRefresco.Emitir(1, "hash", Ahora, TimeSpan.FromDays(7));

        Assert.True(token.EstaVigente(Ahora.AddDays(7).AddSeconds(-1)));
        Assert.False(token.EstaVigente(Ahora.AddDays(7)));
    }

    [Fact]
    public void Revocado_deja_de_estar_vigente_y_conserva_la_primera_fecha()
    {
        var token = TokenRefresco.Emitir(1, "hash", Ahora, TimeSpan.FromDays(7));

        token.Revocar(Ahora);
        token.Revocar(Ahora.AddHours(1));

        Assert.False(token.EstaVigente(Ahora));
        Assert.Equal(Ahora, token.RevocadoEn);
    }
}
