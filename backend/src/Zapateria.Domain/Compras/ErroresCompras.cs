using Zapateria.Domain.Common;

namespace Zapateria.Domain.Compras;

/// <summary>Errores de las compras. El código es estable: el front puede depender de él.</summary>
public static class ErroresCompras
{
    public const string CodigoFaltanPares = "compra.faltan_pares";

    public static readonly Error NoEncontrada = Error.NoEncontrado("compra.no_encontrada", "La compra no existe.");

    public static readonly Error NoEsBorrador = Error.Conflicto(
        "compra.no_es_borrador", "Solo se cambia una compra en borrador; esta ya se confirmó o se anuló.");

    public static readonly Error SinTallas = Error.Conflicto("compra.sin_tallas", "Agrega al menos una talla antes de confirmar.");

    public static readonly Error YaAnulada = Error.Conflicto("compra.ya_anulada", "La compra ya está anulada.");

    public static readonly Error FechaFutura = Error.Validacion("compra.fecha_futura", "La fecha de la compra no puede ser posterior a hoy.");

    public static readonly Error ProveedorNoDisponible = Error.Validacion(
        "compra.proveedor_no_disponible", "El proveedor no existe o está desactivado.");

    public static readonly Error TallaNoDisponible = Error.Validacion(
        "compra.talla_no_disponible", "Alguna talla no existe o está desactivada (ella o su producto); actívala para comprarla.");

    public static readonly Error DemasiadasTallas = Error.Validacion(
        "compra.demasiadas_tallas", $"Una compra lleva como máximo {Compra.TallasMaximas} tallas.");

    public static readonly Error TotalDemasiadoAlto = Error.Validacion(
        "compra.total_demasiado_alto", "El total de la compra no cabe en el sistema: revisa las cantidades y los costos.");

    public static readonly Error AnularExigePermiso = Error.Prohibido(
        "compra.anular_sin_permiso", "Anular una compra confirmada exige el permiso de anular compras.");

    /// <summary>Al anular, si ya no están los pares: dice qué tallas faltan (decisión del dueño: no se anula).</summary>
    public static Error FaltanPares(IEnumerable<string> tallas) => Error.Conflicto(
        CodigoFaltanPares,
        $"No se puede anular: ya no están todos los pares de {string.Join("; ", tallas)}. Corrige la diferencia con un ajuste.");
}
