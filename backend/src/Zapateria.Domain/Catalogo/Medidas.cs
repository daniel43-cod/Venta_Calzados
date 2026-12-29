namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Medidas opcionales de una variante en centímetros. Sirven porque la misma talla varía entre marcas.
/// </summary>
public sealed record Medidas(decimal? LargoPlantillaCm, decimal? AltoCm, decimal? AnchoCm, string? Descripcion)
{
    public const decimal CentimetrosMaximos = 100m;
    public const int DescripcionLongitudMaxima = 200;

    public static Medidas Ninguna { get; } = new(null, null, null, null);

    /// <summary>Vacía o mayor que cero, hasta 100 cm y con 2 decimales como máximo (numeric(5,2)).</summary>
    public static bool CentimetrosValidos(decimal? valor) =>
        valor is null || (valor > 0 && valor <= CentimetrosMaximos && decimal.Round(valor.Value, 2) == valor);
}
