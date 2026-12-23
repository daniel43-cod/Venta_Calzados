using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Seguridad;

/// <summary>
/// JWT de acceso firmado con HS256 (solo lleva el id del usuario: los permisos se consultan en cada petición)
/// y tokens de renovación aleatorios de 256 bits, guardados como SHA-256.
/// </summary>
internal sealed class GeneradorTokens(IOptions<OpcionesJwt> opciones, TimeProvider reloj) : IGeneradorTokens
{
    private const int BytesTokenRefresco = 32;

    private readonly JsonWebTokenHandler _manejador = new();

    public TokenAcceso GenerarAcceso(Usuario usuario)
    {
        var config = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(config.MinutosVigencia);

        var token = _manejador.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = config.Emisor,
            Audience = config.Audiencia,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            ]),
            SigningCredentials = new SigningCredentials(config.ClaveDeFirma(), SecurityAlgorithms.HmacSha256),
        });

        return new TokenAcceso(token, expira);
    }

    public string GenerarRefresco() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(BytesTokenRefresco));

    public string CalcularHashRefresco(string tokenRefresco) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(tokenRefresco)));
}
