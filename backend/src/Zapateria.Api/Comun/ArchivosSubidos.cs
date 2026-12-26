using Zapateria.Application.Catalogo.Imagenes;

namespace Zapateria.Api.Comun;

/// <summary>Límites y lectura de las fotos que llegan en formularios multipart.</summary>
internal static class ArchivosSubidos
{
    /// <summary>La foto (10 MB como máximo) más el resto del formulario; lo que pase de aquí se corta antes de leerlo.</summary>
    public const long BytesMaximosPeticion = ImagenesProducto.BytesMaximos + (1024 * 1024);

    /// <summary>
    /// Copia la foto a memoria para procesarla. Sin archivo devuelve vacío, y el caso de uso responde
    /// "Elige una foto" como cualquier otro error de validación de la imagen.
    /// </summary>
    public static async Task<ReadOnlyMemory<byte>> LeerAsync(IFormFile? archivo, CancellationToken cancellationToken)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return ReadOnlyMemory<byte>.Empty;
        }

        using var memoria = new MemoryStream((int)Math.Min(archivo.Length, BytesMaximosPeticion));
        await archivo.CopyToAsync(memoria, cancellationToken);
        return memoria.ToArray();
    }
}
