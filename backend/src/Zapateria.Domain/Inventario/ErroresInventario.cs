using Zapateria.Domain.Common;

namespace Zapateria.Domain.Inventario;

public static class ErroresInventario
{
    public const string CodigoExistenciaInsuficiente = "inventario.existencia_insuficiente";

    /// <summary>Quien lo usa (compra, ajuste, venta) puede envolverlo con el nombre del producto y la talla.</summary>
    public static Error ExistenciaInsuficiente(int disponible) => Error.Conflicto(
        CodigoExistenciaInsuficiente,
        disponible == 0 ? "No quedan pares de esta talla." : $"Solo quedan {disponible} {(disponible == 1 ? "par" : "pares")} de esta talla.");

    public static readonly Error VarianteNoEncontrada = Error.NoEncontrado(
        "inventario.variante_no_encontrada", "Alguna de las tallas no existe.");

    public static readonly Error TallaNoEncontrada = Error.NoEncontrado("inventario.talla_no_encontrada", "Esa talla no existe.");

    public static readonly Error SinCosto = Error.Conflicto(
        "inventario.sin_costo", "Esta talla todavía no tiene costo: registra sus pares como una compra.");

    public static readonly Error ConteoSinDiferencia = Error.Conflicto(
        "inventario.conteo_sin_diferencia", "El conteo coincide con la existencia: no hay nada que ajustar.");
}
