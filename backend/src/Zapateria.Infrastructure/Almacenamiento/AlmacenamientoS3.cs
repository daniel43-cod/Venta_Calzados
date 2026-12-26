using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Infrastructure.Almacenamiento;

/// <summary>Archivos en un bucket S3 privado; la lectura es siempre con URL firmada que vence.</summary>
internal sealed class AlmacenamientoS3(IAmazonS3 s3, IOptions<OpcionesAlmacenamiento> opciones, TimeProvider reloj)
    : IAlmacenamientoArchivos
{
    /// <summary>Cada clave es única y su contenido no cambia, así que el navegador la puede guardar en caché sin preguntar.</summary>
    private const string CacheInmutable = "private, max-age=31536000, immutable";

    private readonly OpcionesAlmacenamiento _opciones = opciones.Value;

    public async Task GuardarAsync(string clave, ReadOnlyMemory<byte> contenido, string tipoContenido, CancellationToken cancellationToken)
    {
        using var flujo = new MemoryStream(contenido.ToArray(), writable: false);
        var solicitud = new PutObjectRequest
        {
            BucketName = _opciones.Bucket,
            Key = clave,
            InputStream = flujo,
            ContentType = tipoContenido,
            Headers = { CacheControl = CacheInmutable },
        };
        await s3.PutObjectAsync(solicitud, cancellationToken);
    }

    public async Task EliminarAsync(string clave, CancellationToken cancellationToken) =>
        await s3.DeleteObjectAsync(_opciones.Bucket, clave, cancellationToken);

    public string UrlTemporal(string clave) =>
        s3.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = _opciones.Bucket,
            Key = clave,
            Verb = HttpVerb.GET,
            Expires = reloj.GetUtcNow().UtcDateTime.AddMinutes(_opciones.MinutosUrlFirmada),
            Protocol = EsHttpLocal() ? Protocol.HTTP : Protocol.HTTPS,
        });

    /// <summary>RustFS en desarrollo corre sin TLS; S3 de verdad es siempre HTTPS.</summary>
    private bool EsHttpLocal() =>
        _opciones.UsaServicioPropio && _opciones.UrlServicio!.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
}
