using System.Text;
using Zapateria.Application.Catalogo.Imagenes;

namespace Zapateria.Tests.Aplicacion.Catalogo;

public class DeteccionFormatoTests
{
    [Fact]
    public void Reconoce_jpeg_png_y_webp_por_sus_primeros_bytes()
    {
        Assert.Equal(FormatoImagen.Jpeg, DeteccionFormato.Detectar(ImagenesDePrueba.Jpeg(4, 4)));
        Assert.Equal(FormatoImagen.Png, DeteccionFormato.Detectar(ImagenesDePrueba.Png(4, 4)));
        Assert.Equal(FormatoImagen.Webp, DeteccionFormato.Detectar(ImagenesDePrueba.Webp(4, 4)));
    }

    [Theory]
    [InlineData("hola, no soy una foto")]
    [InlineData("%PDF-1.7")]
    [InlineData("GIF89a")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>")] // un SVG puede llevar scripts
    [InlineData("RIFF\0\0\0\0WAVE")] // otro archivo RIFF (audio)
    [InlineData("RIFF")]
    [InlineData("")]
    public void Rechaza_cualquier_otro_archivo_aunque_lo_hayan_renombrado(string contenido)
    {
        Assert.Null(DeteccionFormato.Detectar(Encoding.ASCII.GetBytes(contenido)));
    }
}
