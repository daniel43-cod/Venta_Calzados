using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Foto de un producto, guardada en S3 (aquí solo va la clave). Puede ser de un color o general.
/// No se borra: se quita (inactiva) para conservar el historial.
/// </summary>
public sealed class ProductoImagen : Entidad
{
    public const int ClaveLongitudMaxima = 200;

    private ProductoImagen()
    {
    }

    internal ProductoImagen(string clave, long? colorId, int orden)
    {
        Clave = clave;
        ColorId = colorId;
        Orden = orden;
        Activo = true;
    }

    public long ProductoId { get; private set; }
    public long? ColorId { get; private set; }

    /// <summary>Clave base en S3; cada tamaño (miniatura, grande) se guarda con un sufijo a partir de ella.</summary>
    public string Clave { get; private set; } = string.Empty;

    public int Orden { get; private set; }
    public bool EsPrincipal { get; private set; }
    public bool Activo { get; private set; }

    internal void MarcarPrincipal(bool esPrincipal) => EsPrincipal = esPrincipal;

    internal void Quitar()
    {
        Activo = false;
        EsPrincipal = false;
    }
}
