namespace Zapateria.Application.Catalogo.Imagenes;

/// <summary>Formatos de foto que se aceptan al subir.</summary>
public enum FormatoImagen
{
    Jpeg,
    Png,
    Webp,
}

/// <summary>
/// Reconoce el formato por los primeros bytes del archivo (su "firma"), no por la extensión ni por el tipo que
/// dice el navegador: un archivo renombrado a .jpg no engaña a esta revisión.
/// </summary>
public static class DeteccionFormato
{
    private static readonly byte[] FirmaJpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] FirmaRiff = "RIFF"u8.ToArray();
    private static readonly byte[] FirmaWebp = "WEBP"u8.ToArray();

    /// <summary>En un WebP, "WEBP" va después de "RIFF" y 4 bytes de tamaño.</summary>
    private const int PosicionWebp = 8;

    public static FormatoImagen? Detectar(ReadOnlySpan<byte> inicio)
    {
        if (inicio.StartsWith(FirmaJpeg))
        {
            return FormatoImagen.Jpeg;
        }

        if (inicio.StartsWith(FirmaPng))
        {
            return FormatoImagen.Png;
        }

        return inicio.StartsWith(FirmaRiff) && inicio.Length >= PosicionWebp + FirmaWebp.Length
            && inicio.Slice(PosicionWebp, FirmaWebp.Length).SequenceEqual(FirmaWebp)
            ? FormatoImagen.Webp
            : null;
    }
}
