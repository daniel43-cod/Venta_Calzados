using Amazon;
using Amazon.Runtime;
using Amazon.S3;

namespace Zapateria.Infrastructure.Almacenamiento;

internal static class ClienteS3
{
    /// <summary>
    /// Arma el cliente: con UrlServicio habla con RustFS (rutas tipo localhost:9000/bucket/clave);
    /// sin credenciales en la configuración usa las del entorno (rol de IAM en el servidor).
    /// </summary>
    public static IAmazonS3 Crear(OpcionesAlmacenamiento opciones)
    {
        var configuracion = new AmazonS3Config { RegionEndpoint = RegionEndpoint.GetBySystemName(opciones.Region) };
        if (opciones.UsaServicioPropio)
        {
            configuracion.ServiceURL = opciones.UrlServicio;
            configuracion.ForcePathStyle = true;
            configuracion.AuthenticationRegion = opciones.Region;
        }

        return opciones.TieneCredenciales
            ? new AmazonS3Client(new BasicAWSCredentials(opciones.ClaveAcceso, opciones.ClaveSecreta), configuracion)
            : new AmazonS3Client(configuracion);
    }
}
