using Zapateria.Domain.Common;

namespace Zapateria.Application.Catalogo.Basicos;

/// <summary>Errores de marcas, categorías, colores y tallas. El código es estable: el front puede depender de él.</summary>
public static class ErroresCatalogoBasico
{
    public static readonly Error MarcaNoEncontrada = Error.NoEncontrado("marca.no_encontrada", "La marca no existe.");
    public static readonly Error MarcaRepetida = Error.Conflicto("marca.nombre_repetido", "Ya existe una marca con ese nombre.");

    public static readonly Error CategoriaNoEncontrada = Error.NoEncontrado("categoria.no_encontrada", "La categoría no existe.");
    public static readonly Error CategoriaRepetida = Error.Conflicto("categoria.nombre_repetido", "Ya existe una categoría con ese nombre.");

    public static readonly Error ColorNoEncontrado = Error.NoEncontrado("color.no_encontrado", "El color no existe.");
    public static readonly Error ColorRepetido = Error.Conflicto("color.nombre_repetido", "Ya existe un color con ese nombre.");
    public static readonly Error AbreviaturaRepetida = Error.Conflicto(
        "color.abreviatura_repetida", "Otro color ya usa esa abreviatura; debe ser única porque forma parte del SKU.");

    public static readonly Error TallaNoEncontrada = Error.NoEncontrado("talla.no_encontrada", "La talla no existe.");
    public static readonly Error TallaRepetida = Error.Conflicto("talla.repetida", "Esa talla ya existe en ese sistema.");
}
