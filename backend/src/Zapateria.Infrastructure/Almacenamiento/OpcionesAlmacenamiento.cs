using System.ComponentModel.DataAnnotations;

namespace Zapateria.Infrastructure.Almacenamiento;

/// <summary>
/// Sección "Almacenamiento". En producción apunta a un bucket privado de S3 y toma las credenciales del rol de IAM
/// del servidor (sin claves en la configuración). En desarrollo apunta a RustFS en Docker, con sus credenciales locales.
/// </summary>
public sealed class OpcionesAlmacenamiento
{
    public const string Seccion = "Almacenamiento";

    [Required]
    public string Bucket { get; init; } = string.Empty;

    [Required]
    public string Region { get; init; } = "us-east-1";

    /// <summary>Solo para un servidor compatible con S3 (RustFS en desarrollo y pruebas). Vacío = Amazon S3.</summary>
    public string? UrlServicio { get; init; }

    /// <summary>Vacías = credenciales del entorno (rol de IAM del servidor en producción).</summary>
    public string? ClaveAcceso { get; init; }

    public string? ClaveSecreta { get; init; }

    /// <summary>Cuánto vale una URL firmada de lectura.</summary>
    [Range(1, 24 * 60)]
    public int MinutosUrlFirmada { get; init; } = 60;

    /// <summary>Solo en desarrollo y pruebas: crea el bucket al arrancar si no existe. En producción el bucket se crea en AWS.</summary>
    public bool CrearBucketSiFalta { get; init; }

    public bool UsaServicioPropio => !string.IsNullOrWhiteSpace(UrlServicio);

    public bool TieneCredenciales => !string.IsNullOrWhiteSpace(ClaveAcceso) && !string.IsNullOrWhiteSpace(ClaveSecreta);
}
