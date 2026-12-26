using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using Zapateria.Tests.Integracion;

[assembly: AssemblyFixture(typeof(RustfsFixture))]

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Un RustFS real (compatible con S3) en Docker, para probar la subida de fotos y las URL firmadas
/// tal como funcionarán con Amazon S3. Se usa el contenedor genérico: el módulo de MinIO de Testcontainers
/// va atrasado de versión y MinIO ya no publica imágenes.
/// </summary>
public sealed class RustfsFixture : IAsyncLifetime
{
    public const string Imagen = "rustfs/rustfs:1.1.0";
    private const int PuertoS3 = 9000;
    private const string ClaveAcceso = "pruebas";
    private const string ClaveSecreta = "pruebas-secreta-123";

    private readonly IContainer _contenedor = new ContainerBuilder(Imagen)
        .WithEnvironment("RUSTFS_ACCESS_KEY", ClaveAcceso)
        .WithEnvironment("RUSTFS_SECRET_KEY", ClaveSecreta)
        .WithPortBinding(PuertoS3, assignRandomHostPort: true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(PuertoS3).ForPath("/health")))
        .Build();

    public string UrlServicio => $"http://{_contenedor.Hostname}:{_contenedor.GetMappedPublicPort(PuertoS3)}";

    /// <summary>Configuración "Almacenamiento" que apunta a este RustFS; cada prueba usa su propio bucket.</summary>
    public Dictionary<string, string?> Configuracion(string bucket) => new()
    {
        ["Almacenamiento:Bucket"] = bucket,
        ["Almacenamiento:UrlServicio"] = UrlServicio,
        ["Almacenamiento:ClaveAcceso"] = ClaveAcceso,
        ["Almacenamiento:ClaveSecreta"] = ClaveSecreta,
        ["Almacenamiento:CrearBucketSiFalta"] = "true",
    };

    /// <summary>Para las pruebas que no tocan fotos: configuración válida que nunca se conecta.</summary>
    public static Dictionary<string, string?> ConfiguracionSinUso() => new()
    {
        ["Almacenamiento:Bucket"] = "sin-uso",
        ["Almacenamiento:UrlServicio"] = "http://127.0.0.1:9",
    };

    public async ValueTask InitializeAsync() => await _contenedor.StartAsync();

    public async ValueTask DisposeAsync() => await _contenedor.DisposeAsync();
}
