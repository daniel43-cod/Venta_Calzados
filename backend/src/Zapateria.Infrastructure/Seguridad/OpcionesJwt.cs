using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Zapateria.Infrastructure.Seguridad;

/// <summary>
/// Firma de los tokens de acceso (sección "Jwt"). La clave es secreta: en desarrollo va en user-secrets
/// y en producción en una variable de entorno. Emisor, audiencia y vigencia van en appsettings.json.
/// </summary>
public sealed class OpcionesJwt
{
    public const string Seccion = "Jwt";

    /// <summary>HS256 necesita al menos 256 bits de clave.</summary>
    public const int ClaveLongitudMinima = 32;

    [Required]
    public string Emisor { get; init; } = string.Empty;

    [Required]
    public string Audiencia { get; init; } = string.Empty;

    [Required]
    [MinLength(ClaveLongitudMinima)]
    public string ClaveFirma { get; init; } = string.Empty;

    [Range(1, 60)]
    public int MinutosVigencia { get; init; } = 15;

    /// <summary>La misma clave firma los tokens (Infrastructure) y los valida (configuración de JwtBearer en la API).</summary>
    public SymmetricSecurityKey ClaveDeFirma() => new(Encoding.UTF8.GetBytes(ClaveFirma));
}
