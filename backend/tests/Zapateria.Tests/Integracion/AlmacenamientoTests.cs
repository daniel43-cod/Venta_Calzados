using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Zapateria.Application;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Infrastructure;
using Zapateria.Infrastructure.Almacenamiento;

namespace Zapateria.Tests.Integracion;

/// <summary>Subida de fotos y URL firmadas contra un servidor S3 real (RustFS en Docker).</summary>
public class AlmacenamientoTests(RustfsFixture rustfs) : IAsyncLifetime
{
    private static readonly HttpClient Http = new();

    private ServiceProvider _servicios = null!;
    private AsyncServiceScope _alcance;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _servicios = Proveedor(rustfs.Configuracion($"pruebas-{Guid.NewGuid():N}"));

        _alcance = _servicios.CreateAsyncScope();
        await _servicios.InicializarAlmacenamientoAsync(Cancelacion);
    }

    public async ValueTask DisposeAsync()
    {
        await _alcance.DisposeAsync();
        await _servicios.DisposeAsync();
    }

    [Fact]
    public async Task Sube_la_foto_y_la_url_firmada_devuelve_el_webp_con_cache_inmutable()
    {
        var clave = await SubirAsync();

        using var respuesta = await Http.GetAsync(UrlVigente(clave, TamanoImagen.Grande), Cancelacion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("image/webp", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Contains("immutable", respuesta.Headers.CacheControl?.ToString());
        var contenido = await respuesta.Content.ReadAsByteArrayAsync(Cancelacion);
        Assert.Equal(SKEncodedImageFormat.Webp, ImagenesDePrueba.Formato(contenido));
        Assert.Equal((1600, 1200), ImagenesDePrueba.Dimensiones(contenido));
    }

    [Fact]
    public async Task Sin_firma_el_archivo_no_se_puede_leer()
    {
        var clave = await SubirAsync();
        var sinFirma = UrlVigente(clave, TamanoImagen.Miniatura).Split('?')[0];

        using var respuesta = await Http.GetAsync(sinFirma, Cancelacion);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task La_url_firmada_vence_en_una_hora()
    {
        var clave = await SubirAsync();

        var url = new Uri(UrlVigente(clave, TamanoImagen.Miniatura));

        // Una hora, con un margen de segundos por el redondeo entre que se lee el reloj y se firma.
        var segundos = int.Parse(System.Web.HttpUtility.ParseQueryString(url.Query)["X-Amz-Expires"]!, System.Globalization.CultureInfo.InvariantCulture);
        Assert.InRange(segundos, 3595, 3605);
    }

    [Fact]
    public async Task Una_firma_alterada_se_rechaza()
    {
        var clave = await SubirAsync();
        var url = UrlVigente(clave, TamanoImagen.Miniatura);
        var inicioFirma = url.IndexOf("X-Amz-Signature=", StringComparison.Ordinal) + "X-Amz-Signature=".Length;
        var alterada = string.Concat(url.AsSpan(0, inicioFirma), url[inicioFirma] == 'a' ? "b" : "a", url.AsSpan(inicioFirma + 1));

        using var respuesta = await Http.GetAsync(alterada, Cancelacion);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Limpiar_una_foto_huerfana_borra_sus_archivos()
    {
        var clave = await SubirAsync();

        await Imagenes().EliminarHuerfanaAsync(clave, Cancelacion);

        foreach (var tamano in Enum.GetValues<TamanoImagen>())
        {
            using var respuesta = await Http.GetAsync(UrlVigente(clave, tamano), Cancelacion);
            Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        }
    }

    [Fact]
    public async Task Crear_el_bucket_otra_vez_no_falla()
    {
        await _servicios.InicializarAlmacenamientoAsync(Cancelacion);
    }

    [Fact]
    public async Task Sin_almacen_encendido_se_detiene_con_un_mensaje_claro()
    {
        var configuracion = RustfsFixture.ConfiguracionSinUso();
        configuracion["Almacenamiento:CrearBucketSiFalta"] = "true";
        configuracion["Almacenamiento:ClaveAcceso"] = "sin-uso";
        configuracion["Almacenamiento:ClaveSecreta"] = "sin-uso";
        await using var servicios = Proveedor(configuracion);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => servicios.InicializarAlmacenamientoAsync(Cancelacion));

        Assert.Contains("No se pudo conectar con el almacén de fotos", error.Message);
        Assert.Contains("docker compose", error.Message);
    }

    private static ServiceProvider Proveedor(Dictionary<string, string?> configuracion)
    {
        configuracion["ConnectionStrings:Zapateria"] = "Host=127.0.0.1;Database=sin_uso"; // estas pruebas no usan la base
        var servicios = new ServiceCollection().AddLogging();
        servicios.AddApplication();
        servicios.AddInfrastructure(new ConfigurationBuilder().AddInMemoryCollection(configuracion).Build());
        return servicios.BuildServiceProvider(validateScopes: true);
    }

    private async Task<string> SubirAsync()
    {
        var resultado = await Imagenes().SubirAsync(ImagenesDePrueba.Jpeg(2000, 1500), Cancelacion);
        Assert.True(resultado.EsExito, resultado.Error?.Mensaje);
        return resultado.Valor;
    }

    private string UrlVigente(string clave, TamanoImagen tamano) => Imagenes().Url(clave, tamano);

    private ImagenesProducto Imagenes() => _alcance.ServiceProvider.GetRequiredService<ImagenesProducto>();
}
