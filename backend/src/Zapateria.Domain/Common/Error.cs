namespace Zapateria.Domain.Common;

/// <summary>Clase de error de negocio. La API la traduce al código HTTP que corresponde.</summary>
public enum TipoError
{
    Validacion,
    NoEncontrado,
    Conflicto,
    Prohibido,
    NoAutorizado,
}

/// <summary>Error de negocio con un código estable (para el front) y un mensaje para la persona.</summary>
public sealed record Error(string Codigo, string Mensaje, TipoError Tipo)
{
    public static Error Validacion(string codigo, string mensaje) => new(codigo, mensaje, TipoError.Validacion);
    public static Error NoEncontrado(string codigo, string mensaje) => new(codigo, mensaje, TipoError.NoEncontrado);
    public static Error Conflicto(string codigo, string mensaje) => new(codigo, mensaje, TipoError.Conflicto);
    public static Error Prohibido(string codigo, string mensaje) => new(codigo, mensaje, TipoError.Prohibido);
    public static Error NoAutorizado(string codigo, string mensaje) => new(codigo, mensaje, TipoError.NoAutorizado);
}
