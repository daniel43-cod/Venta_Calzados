using Zapateria.Domain.Common;

namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Token de renovación de sesión. Solo se guarda su hash; es rotativo (cada uso emite uno nuevo
/// y revoca el anterior) y se puede revocar, por ejemplo al desactivar al usuario.
/// </summary>
public sealed class TokenRefresco : Entidad
{
    private TokenRefresco()
    {
    }

    public long UsuarioId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime ExpiraEn { get; private set; }
    public DateTime? RevocadoEn { get; private set; }

    public static TokenRefresco Emitir(long usuarioId, string tokenHash, DateTime ahora, TimeSpan vigencia) => new()
    {
        UsuarioId = usuarioId,
        TokenHash = tokenHash,
        ExpiraEn = ahora + vigencia,
    };

    public bool EstaRevocado => RevocadoEn is not null;

    public bool EstaVigente(DateTime ahora) => !EstaRevocado && ahora < ExpiraEn;

    public void Revocar(DateTime ahora) => RevocadoEn ??= ahora;
}
