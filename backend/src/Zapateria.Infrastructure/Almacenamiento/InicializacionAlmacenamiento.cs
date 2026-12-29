using Amazon.S3;
using Amazon.S3.Util;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Zapateria.Infrastructure.Almacenamiento;

public static class InicializacionAlmacenamiento
{
    /// <summary>
    /// En desarrollo y pruebas (CrearBucketSiFalta) crea el bucket si no existe, para no hacerlo a mano.
    /// En producción no hace nada: el bucket y sus permisos se configuran en AWS.
    /// </summary>
    public static async Task InicializarAlmacenamientoAsync(this IServiceProvider servicios, CancellationToken cancellationToken)
    {
        var opciones = servicios.GetRequiredService<IOptions<OpcionesAlmacenamiento>>().Value;
        if (!opciones.CrearBucketSiFalta)
        {
            return;
        }

        var s3 = servicios.GetRequiredService<IAmazonS3>();
        try
        {
            if (!await AmazonS3Util.DoesS3BucketExistV2Async(s3, opciones.Bucket))
            {
                await s3.PutBucketAsync(opciones.Bucket, cancellationToken);
            }
        }
        catch (HttpRequestException error)
        {
            // Sin el almacén no se pueden guardar fotos: se detiene con un mensaje claro en vez del volcado del SDK.
            throw new InvalidOperationException(
                $"No se pudo conectar con el almacén de fotos en {opciones.UrlServicio}. " +
                "Levántalo con: docker compose -f docker-compose.dev.yml up -d",
                error);
        }
    }
}
