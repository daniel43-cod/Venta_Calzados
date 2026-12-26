using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Productos;

/// <summary>Errores de los casos de uso de productos. Las reglas del producto mismo están en ErroresCatalogo (Domain).</summary>
public static class ErroresProductos
{
    public static readonly Error NoEncontrado = Error.NoEncontrado("producto.no_encontrado", "El producto no existe.");

    public static readonly Error CodigoEnUso = Error.Conflicto(
        "producto.codigo_repetido", "Otro producto ya usa ese código; debe ser único porque inicia el SKU de sus variantes.");

    public static readonly Error MarcaInexistente = Error.Validacion("producto.marca_inexistente", "La marca elegida no existe.");

    public static readonly Error CategoriaInexistente = Error.Validacion("producto.categoria_inexistente", "La categoría elegida no existe.");

    public static readonly Error ColorInexistente = Error.Validacion("variante.color_inexistente", "Alguno de los colores elegidos no existe.");

    public static readonly Error TallaInexistente = Error.Validacion("variante.talla_inexistente", "Alguna de las tallas elegidas no existe.");

    public static readonly Error YaTieneCodigoBarras = Error.Conflicto(
        "variante.ya_tiene_codigo_barras", "La variante ya tiene código de barras; bórralo primero si quieres generar otro.");

    public static Error DemasiadasImagenes(int maximo) => Error.Conflicto(
        "imagen.demasiadas", $"Un producto puede tener hasta {maximo} fotos; quita una antes de agregar otra.");

    public static readonly Error SinCodigosLibres = Error.Conflicto(
        "variante.sin_codigos_libres", "No se pudo generar un código de barras libre; intenta de nuevo.");
}
