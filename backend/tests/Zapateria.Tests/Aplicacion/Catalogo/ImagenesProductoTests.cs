using System.Text;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Domain.Common;

namespace Zapateria.Tests.Aplicacion.Catalogo;

public class ImagenesProductoTests
{
    private readonly AlmacenamientoEnMemoria _almacen = new();
    private readonly ProcesadorFalso _procesador = new();
    private readonly ImagenesProducto _imagenes;

    public ImagenesProductoTests() => _imagenes = new ImagenesProducto(_almacen, _procesador);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Guarda_los_dos_tamanos_en_webp_con_un_nombre_aleatorio()
    {
        var resultado = await _imagenes.SubirAsync(ImagenesDePrueba.Jpeg(10, 10), Cancelacion);

        Assert.True(resultado.EsExito);
        Assert.Matches("^productos/[0-9a-f]{32}$", resultado.Valor);
        Assert.Equal(
            [$"{resultado.Valor}-miniatura.webp", $"{resultado.Valor}-grande.webp"],
            _almacen.Archivos.Keys.Order(StringComparer.Ordinal).Reverse());
        Assert.All(_almacen.Tipos.Values, tipo => Assert.Equal("image/webp", tipo));
        Assert.Equal(_procesador.Miniatura, _almacen.Archivos[$"{resultado.Valor}-miniatura.webp"]);
        Assert.Equal(_procesador.Grande, _almacen.Archivos[$"{resultado.Valor}-grande.webp"]);
    }

    [Fact]
    public async Task Cada_foto_recibe_una_clave_distinta()
    {
        var primera = await _imagenes.SubirAsync(ImagenesDePrueba.Png(4, 4), Cancelacion);
        var segunda = await _imagenes.SubirAsync(ImagenesDePrueba.Png(4, 4), Cancelacion);

        Assert.NotEqual(primera.Valor, segunda.Valor);
    }

    [Fact]
    public async Task Un_archivo_vacio_se_rechaza_sin_procesarlo()
    {
        await AssertRechazadoSinProcesarAsync([], ErroresImagenes.Vacia);
    }

    [Fact]
    public async Task Mas_de_10_mb_se_rechaza_sin_procesarlo()
    {
        var pesado = new byte[ImagenesProducto.BytesMaximos + 1];
        ImagenesDePrueba.Jpeg(2, 2).CopyTo(pesado, 0);

        await AssertRechazadoSinProcesarAsync(pesado, ErroresImagenes.MuyPesada);
    }

    [Fact]
    public async Task Un_archivo_que_no_es_foto_se_rechaza_aunque_se_llame_jpg()
    {
        await AssertRechazadoSinProcesarAsync(Encoding.UTF8.GetBytes("<script>alert(1)</script>"), ErroresImagenes.FormatoNoPermitido);
    }

    [Fact]
    public async Task Si_la_foto_no_se_puede_procesar_no_se_guarda_nada()
    {
        _procesador.Error = ErroresImagenes.Danada;

        var resultado = await _imagenes.SubirAsync(ImagenesDePrueba.Jpeg(4, 4), Cancelacion);

        Assert.Equal(ErroresImagenes.Danada, resultado.Error);
        Assert.Empty(_almacen.Archivos);
    }

    [Fact]
    public async Task Limpiar_una_foto_huerfana_quita_sus_dos_tamanos()
    {
        var clave = (await _imagenes.SubirAsync(ImagenesDePrueba.Jpeg(4, 4), Cancelacion)).Valor;

        await _imagenes.EliminarHuerfanaAsync(clave, Cancelacion);

        Assert.Empty(_almacen.Archivos);
    }

    [Fact]
    public void La_url_apunta_al_tamano_pedido()
    {
        Assert.Equal("firmada:productos/abc-miniatura.webp", _imagenes.Url("productos/abc", TamanoImagen.Miniatura));
        Assert.Equal("firmada:productos/abc-grande.webp", _imagenes.Url("productos/abc", TamanoImagen.Grande));
    }

    private async Task AssertRechazadoSinProcesarAsync(byte[] archivo, Error esperado)
    {
        var resultado = await _imagenes.SubirAsync(archivo, Cancelacion);

        Assert.Equal(esperado, resultado.Error);
        Assert.Equal(0, _procesador.Llamadas);
        Assert.Empty(_almacen.Archivos);
    }

    private sealed class AlmacenamientoEnMemoria : IAlmacenamientoArchivos
    {
        public Dictionary<string, byte[]> Archivos { get; } = [];
        public Dictionary<string, string> Tipos { get; } = [];

        public Task GuardarAsync(string clave, ReadOnlyMemory<byte> contenido, string tipoContenido, CancellationToken cancellationToken)
        {
            Archivos[clave] = contenido.ToArray();
            Tipos[clave] = tipoContenido;
            return Task.CompletedTask;
        }

        public Task EliminarAsync(string clave, CancellationToken cancellationToken)
        {
            Archivos.Remove(clave);
            Tipos.Remove(clave);
            return Task.CompletedTask;
        }

        public string UrlTemporal(string clave) => $"firmada:{clave}";
    }

    private sealed class ProcesadorFalso : IProcesadorImagenes
    {
        public byte[] Miniatura { get; } = [1, 2, 3];
        public byte[] Grande { get; } = [4, 5, 6, 7];
        public Error? Error { get; set; }
        public int Llamadas { get; private set; }

        public Resultado<ImagenProcesada> Procesar(ReadOnlyMemory<byte> original)
        {
            Llamadas++;
            return Error is null ? new ImagenProcesada(Miniatura, Grande) : Error;
        }
    }
}
