using SkiaSharp;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Infrastructure.Imagenes;

namespace Zapateria.Tests.Infraestructura;

public class ProcesadorImagenesSkiaTests
{
    private readonly ProcesadorImagenesSkia _procesador = new();

    [Fact]
    public void Reduce_una_foto_grande_a_los_dos_tamanos_sin_deformarla()
    {
        var resultado = _procesador.Procesar(ImagenesDePrueba.Png(2400, 1200));

        Assert.True(resultado.EsExito);
        Assert.Equal((300, 150), ImagenesDePrueba.Dimensiones(resultado.Valor.Miniatura));
        Assert.Equal((1600, 800), ImagenesDePrueba.Dimensiones(resultado.Valor.Grande));
    }

    [Fact]
    public void Una_foto_vertical_se_reduce_por_su_lado_mayor()
    {
        var resultado = _procesador.Procesar(ImagenesDePrueba.Jpeg(900, 1800));

        Assert.Equal((150, 300), ImagenesDePrueba.Dimensiones(resultado.Valor.Miniatura));
        Assert.Equal((800, 1600), ImagenesDePrueba.Dimensiones(resultado.Valor.Grande));
    }

    [Fact]
    public void Nunca_agranda_una_foto_pequena()
    {
        var resultado = _procesador.Procesar(ImagenesDePrueba.Png(200, 100));

        Assert.Equal((200, 100), ImagenesDePrueba.Dimensiones(resultado.Valor.Miniatura));
        Assert.Equal((200, 100), ImagenesDePrueba.Dimensiones(resultado.Valor.Grande));
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    public void Todo_formato_aceptado_sale_en_webp(string formato)
    {
        var original = formato switch
        {
            "png" => ImagenesDePrueba.Png(64, 64),
            "jpeg" => ImagenesDePrueba.Jpeg(64, 64),
            _ => ImagenesDePrueba.Webp(64, 64),
        };

        var resultado = _procesador.Procesar(original);

        Assert.Equal(SKEncodedImageFormat.Webp, ImagenesDePrueba.Formato(resultado.Valor.Miniatura));
        Assert.Equal(SKEncodedImageFormat.Webp, ImagenesDePrueba.Formato(resultado.Valor.Grande));
    }

    [Fact]
    public void Un_archivo_con_cabecera_de_jpeg_pero_danado_se_rechaza()
    {
        byte[] danado = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01, 0x02, 0x03];

        Assert.Equal(ErroresImagenes.Danada, _procesador.Procesar(danado).Error);
    }

    [Fact]
    public void Una_foto_que_dice_tener_demasiados_pixeles_se_rechaza_antes_de_decodificarla()
    {
        var bomba = ImagenesDePrueba.PngQueDiceMedir(20_000, 20_000);

        Assert.Equal(ErroresImagenes.DemasiadosPixeles, _procesador.Procesar(bomba).Error);
    }
}
