using SkiaSharp;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Catalogo.Imagenes;
using Zapateria.Domain.Common;

namespace Zapateria.Infrastructure.Imagenes;

/// <summary>Procesa fotos con SkiaSharp (licencia MIT): endereza, reduce sin agrandar y codifica en WebP.</summary>
internal sealed class ProcesadorImagenesSkia : IProcesadorImagenes
{
    public const int LadoMiniatura = 300;
    public const int LadoGrande = 1600;
    public const int CalidadWebp = 80;

    /// <summary>
    /// Tope de píxeles antes de decodificar: un archivo pequeño puede declarar dimensiones enormes y agotar la memoria
    /// ("bomba de descompresión"). 40 megapíxeles cubren cualquier cámara de celular.
    /// </summary>
    public const long PixelesMaximos = 40_000_000;

    private static readonly SKSamplingOptions Muestreo = new(SKCubicResampler.Mitchell);

    public Resultado<ImagenProcesada> Procesar(ReadOnlyMemory<byte> original)
    {
        using var datos = SKData.CreateCopy(original.Span);
        using var codec = SKCodec.Create(datos);
        if (codec is null)
        {
            return ErroresImagenes.Danada;
        }

        if ((long)codec.Info.Width * codec.Info.Height > PixelesMaximos)
        {
            return ErroresImagenes.DemasiadosPixeles;
        }

        using var decodificada = Decodificar(codec);
        if (decodificada is null)
        {
            return ErroresImagenes.Danada;
        }

        using var derecha = Enderezar(decodificada, codec.EncodedOrigin);
        return new ImagenProcesada(Codificar(derecha, LadoMiniatura), Codificar(derecha, LadoGrande));
    }

    private static SKBitmap? Decodificar(SKCodec codec)
    {
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap(info);
        var resultado = codec.GetPixels(info, bitmap.GetPixels());
        if (resultado is SKCodecResult.Success or SKCodecResult.IncompleteInput)
        {
            return bitmap;
        }

        bitmap.Dispose();
        return null;
    }

    /// <summary>
    /// Las cámaras guardan la foto "acostada" y anotan su orientación en EXIF; como el WebP final no lleva EXIF,
    /// se aplica aquí la rotación o el reflejo que corresponde.
    /// </summary>
    private static SKBitmap Enderezar(SKBitmap origen, SKEncodedOrigin orientacion)
    {
        if (orientacion == SKEncodedOrigin.TopLeft)
        {
            return origen.Copy();
        }

        var girada = orientacion is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var (ancho, alto) = girada ? (origen.Height, origen.Width) : (origen.Width, origen.Height);
        var destino = new SKBitmap(new SKImageInfo(ancho, alto, origen.ColorType, origen.AlphaType));
        using var lienzo = new SKCanvas(destino);
        AplicarOrientacion(lienzo, orientacion, ancho, alto);
        using var imagenOrigen = SKImage.FromBitmap(origen);
        lienzo.DrawImage(imagenOrigen, 0, 0, Muestreo);
        return destino;
    }

    /// <summary>Transformaciones de las 8 orientaciones EXIF (se aplican de la última a la primera).</summary>
    private static void AplicarOrientacion(SKCanvas lienzo, SKEncodedOrigin orientacion, int ancho, int alto)
    {
        switch (orientacion)
        {
            case SKEncodedOrigin.TopRight: // reflejo horizontal
                lienzo.Translate(ancho, 0);
                lienzo.Scale(-1, 1);
                break;
            case SKEncodedOrigin.BottomRight: // 180°
                lienzo.Translate(ancho, alto);
                lienzo.RotateDegrees(180);
                break;
            case SKEncodedOrigin.BottomLeft: // reflejo vertical
                lienzo.Translate(0, alto);
                lienzo.Scale(1, -1);
                break;
            case SKEncodedOrigin.LeftTop: // transpuesta
                lienzo.Scale(-1, 1);
                lienzo.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightTop: // 90° a la derecha
                lienzo.Translate(ancho, 0);
                lienzo.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom: // transversa
                lienzo.Translate(ancho, alto);
                lienzo.RotateDegrees(90);
                lienzo.Scale(-1, 1);
                break;
            case SKEncodedOrigin.LeftBottom: // 90° a la izquierda
                lienzo.Translate(0, alto);
                lienzo.RotateDegrees(-90);
                break;
        }
    }

    /// <summary>Reduce para que el lado mayor no pase de <paramref name="ladoMaximo"/>; nunca agranda.</summary>
    private static byte[] Codificar(SKBitmap origen, int ladoMaximo)
    {
        var escala = Math.Min(1d, (double)ladoMaximo / Math.Max(origen.Width, origen.Height));
        var ancho = Math.Max(1, (int)Math.Round(origen.Width * escala));
        var alto = Math.Max(1, (int)Math.Round(origen.Height * escala));

        using var reducida = origen.Resize(new SKImageInfo(ancho, alto, origen.ColorType, origen.AlphaType), Muestreo);
        using var imagen = SKImage.FromBitmap(reducida);
        using var codificada = imagen.Encode(SKEncodedImageFormat.Webp, CalidadWebp);
        return codificada.ToArray();
    }
}
