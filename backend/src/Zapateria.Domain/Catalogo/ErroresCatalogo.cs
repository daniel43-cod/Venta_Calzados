using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>Errores de negocio del catálogo. El código es estable: el front puede depender de él.</summary>
public static class ErroresCatalogo
{
    public static readonly Error MarcaInactiva = Error.Conflicto(
        "producto.marca_inactiva", "La marca está desactivada; actívala o elige otra.");

    public static readonly Error CategoriaInactiva = Error.Conflicto(
        "producto.categoria_inactiva", "La categoría está desactivada; actívala o elige otra.");

    public static readonly Error ColorInactivo = Error.Conflicto(
        "variante.color_inactivo", "El color está desactivado; actívalo o elige otro.");

    public static readonly Error TallaInactiva = Error.Conflicto(
        "variante.talla_inactiva", "La talla está desactivada; actívala o elige otra.");

    public static readonly Error SinVariantes = Error.Validacion(
        "variante.lista_vacia", "Elige al menos un color y una talla.");

    public static Error VarianteRepetida(string color, string talla) => Error.Conflicto(
        "variante.repetida", $"El producto ya tiene la variante {color} talla {talla}. Si está desactivada, actívala.");

    public static Error SkuRepetido(string sku) => Error.Conflicto(
        "variante.sku_repetido", $"El SKU {sku} ya lo usa otra variante.");

    public static Error CodigoBarrasRepetido(string codigo) => Error.Conflicto(
        "variante.codigo_barras_repetido", $"El código de barras {codigo} ya lo usa otra variante.");

    public static readonly Error VarianteNoEncontrada = Error.NoEncontrado(
        "variante.no_encontrada", "La variante no existe en este producto.");

    public static readonly Error UltimaVarianteDePublicado = Error.Conflicto(
        "variante.ultima_de_publicado",
        "Es la última variante activa de un producto publicado. Despublica el producto antes de desactivarla.");

    public static readonly Error ImagenNoEncontrada = Error.NoEncontrado(
        "imagen.no_encontrada", "La imagen no existe en este producto.");

    public static readonly Error UltimaImagen = Error.Conflicto(
        "imagen.ultima", "Cada producto necesita al menos una imagen; sube otra antes de quitar esta.");

    public static readonly Error ImagenInactiva = Error.Conflicto(
        "imagen.inactiva", "Esa imagen está quitada; no puede ser la principal.");

    public static readonly Error ProductoInactivo = Error.Conflicto(
        "producto.inactivo", "El producto está desactivado; actívalo primero.");

    public static readonly Error PublicarSinVariantes = Error.Conflicto(
        "producto.publicar_sin_variantes", "Para publicar, el producto necesita al menos una variante activa.");
}
