namespace Zapateria.Domain.Inventario;

/// <summary>Cómo está una talla según sus pares y su existencia mínima (las pastillas verde, ámbar y roja).</summary>
public enum EstadoExistencia
{
    Disponible,

    /// <summary>Le quedan pares, pero no más que su existencia mínima: hay que volver a comprar.</summary>
    BajoMinimo,

    /// <summary>No le queda ningún par.</summary>
    Agotado,
}

public static class ReglaEstadoExistencia
{
    /// <summary>
    /// Agotado con 0 pares; bajo mínimo si quedan pares y son, como mucho, la existencia mínima; si no, disponible.
    /// Las consultas que filtran por estado en SQL repiten esta misma regla (ver ConsultasInventario).
    /// </summary>
    public static EstadoExistencia Calcular(int cantidad, int existenciaMinima) =>
        cantidad == 0 ? EstadoExistencia.Agotado
        : cantidad <= existenciaMinima ? EstadoExistencia.BajoMinimo
        : EstadoExistencia.Disponible;

    /// <summary>
    /// Si la talla aparece en la alerta de existencias bajas: agotada o bajo mínimo, siempre que tenga existencia mínima.
    /// Una existencia mínima de 0 significa "no me avises" (por ejemplo, una talla que no se va a reponer).
    /// La consulta de la alerta repite esta misma regla en SQL (ver AlertaExistencias).
    /// </summary>
    public static bool HayQueReponer(int cantidad, int existenciaMinima) =>
        existenciaMinima > 0 && cantidad <= existenciaMinima;
}
