using Zapateria.Domain.Seguridad;

namespace Zapateria.Application.Abstracciones;

/// <summary>Token de acceso (JWT) ya firmado, con su vencimiento.</summary>
public sealed record TokenAcceso(string Valor, DateTime ExpiraEn);

/// <summary>Emite los tokens de sesión. Lo implementa Infrastructure (firma y aleatoriedad).</summary>
public interface IGeneradorTokens
{
    TokenAcceso GenerarAcceso(Usuario usuario);

    /// <summary>Token de renovación aleatorio. Al cliente se le entrega este valor; en la base solo se guarda su hash.</summary>
    string GenerarRefresco();

    /// <summary>Hash del token de renovación, para guardarlo y buscarlo sin conocer el valor original.</summary>
    string CalcularHashRefresco(string tokenRefresco);
}
