using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Imagenes;

/// <summary>Errores al subir una foto. El código es estable: el front puede depender de él.</summary>
public static class ErroresImagenes
{
    public static readonly Error Vacia = Error.Validacion("imagen.vacia", "El archivo está vacío.");

    public static readonly Error MuyPesada = Error.Validacion(
        "imagen.muy_pesada", $"La foto pesa más de {ImagenesProducto.MegabytesMaximos} MB.");

    public static readonly Error FormatoNoPermitido = Error.Validacion(
        "imagen.formato_no_permitido", "Solo se aceptan fotos JPEG, PNG o WebP.");

    public static readonly Error Danada = Error.Validacion(
        "imagen.danada", "No se pudo leer la foto; puede estar dañada.");

    public static readonly Error DemasiadosPixeles = Error.Validacion(
        "imagen.demasiados_pixeles", "La foto es demasiado grande en píxeles; redúcela antes de subirla.");
}
