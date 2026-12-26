using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Imagenes;

/// <summary>Tamaños en que se guarda cada foto.</summary>
public enum TamanoImagen
{
    /// <summary>Para listados y miniaturas (lado mayor de 300 px).</summary>
    Miniatura,

    /// <summary>Para el detalle y la tienda (lado mayor de 1600 px).</summary>
    Grande,
}

/// <summary>
/// Sube las fotos de productos: revisa peso y tipo real, las procesa y guarda los dos tamaños con un nombre
/// aleatorio. Devuelve la clave base que guarda la base de datos.
/// </summary>
public sealed class ImagenesProducto(IAlmacenamientoArchivos almacenamiento, IProcesadorImagenes procesador)
{
    public const int MegabytesMaximos = 10;
    public const long BytesMaximos = MegabytesMaximos * 1024L * 1024L;
    public const string TipoContenido = "image/webp";

    private const string Carpeta = "productos";

    public async Task<Resultado<string>> SubirAsync(ReadOnlyMemory<byte> archivo, CancellationToken cancellationToken)
    {
        var error = Validar(archivo.Span);
        if (error is not null)
        {
            return error;
        }

        var procesada = procesador.Procesar(archivo);
        if (procesada.EsFalla)
        {
            return procesada.Error;
        }

        var clave = $"{Carpeta}/{Guid.NewGuid():N}";
        await almacenamiento.GuardarAsync(ClaveDe(clave, TamanoImagen.Miniatura), procesada.Valor.Miniatura, TipoContenido, cancellationToken);
        await almacenamiento.GuardarAsync(ClaveDe(clave, TamanoImagen.Grande), procesada.Valor.Grande, TipoContenido, cancellationToken);
        return clave;
    }

    /// <summary>Quita los archivos de una foto que no llegó a guardarse en la base.</summary>
    public async Task EliminarHuerfanaAsync(string clave, CancellationToken cancellationToken)
    {
        foreach (var tamano in Enum.GetValues<TamanoImagen>())
        {
            await almacenamiento.EliminarAsync(ClaveDe(clave, tamano), cancellationToken);
        }
    }

    public string Url(string clave, TamanoImagen tamano) => almacenamiento.UrlTemporal(ClaveDe(clave, tamano));

    public static string ClaveDe(string clave, TamanoImagen tamano) => $"{clave}-{tamano.ToString().ToLowerInvariant()}.webp";

    /// <summary>El peso se revisa antes de decodificar, y el tipo por la firma del archivo, no por su nombre.</summary>
    public static Error? Validar(ReadOnlySpan<byte> archivo) =>
        archivo.IsEmpty ? ErroresImagenes.Vacia
        : archivo.Length > BytesMaximos ? ErroresImagenes.MuyPesada
        : DeteccionFormato.Detectar(archivo) is null ? ErroresImagenes.FormatoNoPermitido
        : null;
}
