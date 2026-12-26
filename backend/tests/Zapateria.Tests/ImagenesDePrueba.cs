using SkiaSharp;

namespace Zapateria.Tests;

/// <summary>Fotos generadas al vuelo para las pruebas (no hay archivos binarios en el repositorio).</summary>
internal static class ImagenesDePrueba
{
    public static byte[] Png(int ancho, int alto) => Crear(ancho, alto, SKEncodedImageFormat.Png);

    public static byte[] Jpeg(int ancho, int alto) => Crear(ancho, alto, SKEncodedImageFormat.Jpeg);

    public static byte[] Webp(int ancho, int alto) => Crear(ancho, alto, SKEncodedImageFormat.Webp);

    /// <summary>Lee ancho y alto de una imagen codificada (sirve para revisar el resultado).</summary>
    public static (int Ancho, int Alto) Dimensiones(byte[] imagen)
    {
        using var codec = SKCodec.Create(SKData.CreateCopy(imagen)) ?? throw new InvalidOperationException("No es una imagen.");
        return (codec.Info.Width, codec.Info.Height);
    }

    public static SKEncodedImageFormat Formato(byte[] imagen)
    {
        using var codec = SKCodec.Create(SKData.CreateCopy(imagen)) ?? throw new InvalidOperationException("No es una imagen.");
        return codec.EncodedFormat;
    }

    /// <summary>
    /// Un PNG de 1x1 al que se le cambian las dimensiones declaradas en su cabecera: pesa unos bytes pero dice
    /// medir <paramref name="ancho"/> x <paramref name="alto"/>, como una "bomba de descompresión".
    /// </summary>
    public static byte[] PngQueDiceMedir(int ancho, int alto)
    {
        var png = Png(1, 1);
        const int inicioIhdr = 12; // firma (8) + largo del bloque (4)
        const int datosIhdr = inicioIhdr + 4; // después del tipo "IHDR"
        EscribirEnteroGrande(png, datosIhdr, ancho);
        EscribirEnteroGrande(png, datosIhdr + 4, alto);
        var crc = Crc32(png.AsSpan(inicioIhdr, 4 + 13));
        EscribirEnteroGrande(png, datosIhdr + 13, unchecked((int)crc));
        return png;
    }

    private static byte[] Crear(int ancho, int alto, SKEncodedImageFormat formato)
    {
        using var bitmap = new SKBitmap(ancho, alto);
        using (var lienzo = new SKCanvas(bitmap))
        {
            lienzo.Clear(new SKColor(0xB8, 0x86, 0x2B));
            using var pincel = new SKPaint { Color = new SKColor(0x1A, 0x17, 0x14) };
            lienzo.DrawRect(0, 0, ancho / 2f, alto / 2f, pincel);
        }

        using var imagen = SKImage.FromBitmap(bitmap);
        using var datos = imagen.Encode(formato, 90);
        return datos.ToArray();
    }

    private static void EscribirEnteroGrande(byte[] destino, int posicion, int valor)
    {
        destino[posicion] = (byte)(valor >> 24);
        destino[posicion + 1] = (byte)(valor >> 16);
        destino[posicion + 2] = (byte)(valor >> 8);
        destino[posicion + 3] = (byte)valor;
    }

    private static uint Crc32(ReadOnlySpan<byte> datos)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in datos)
        {
            crc ^= b;
            for (var i = 0; i < 8; i++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }
}
