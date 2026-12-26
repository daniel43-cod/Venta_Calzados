namespace Zapateria.Application.Abstracciones;

/// <summary>
/// Almacén de archivos privado (S3 en producción, RustFS en desarrollo). Los archivos nunca son públicos:
/// se leen con una URL firmada que vence.
/// </summary>
public interface IAlmacenamientoArchivos
{
    Task GuardarAsync(string clave, ReadOnlyMemory<byte> contenido, string tipoContenido, CancellationToken cancellationToken);

    /// <summary>
    /// Solo para limpiar archivos que quedaron huérfanos (por ejemplo, si falla el guardado en la base después de subirlos).
    /// Los datos del negocio no se borran: se desactivan.
    /// </summary>
    Task EliminarAsync(string clave, CancellationToken cancellationToken);

    /// <summary>URL de lectura firmada y temporal.</summary>
    string UrlTemporal(string clave);
}
