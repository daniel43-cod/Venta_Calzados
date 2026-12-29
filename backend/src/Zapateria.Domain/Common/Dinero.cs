namespace Zapateria.Domain.Common;

/// <summary>Regla de los montos en quetzales: se guardan en numeric(12,2), nunca en float.</summary>
public static class Dinero
{
    public const int Precision = 12;
    public const int Escala = 2;
    public const decimal Maximo = 9_999_999_999.99m;

    /// <summary>Un precio de venta debe ser mayor que cero, caber en numeric(12,2) y tener como máximo 2 decimales.</summary>
    public static bool EsPrecioValido(decimal monto) =>
        monto > 0 && monto <= Maximo && decimal.Round(monto, Escala) == monto;
}
