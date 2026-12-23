using System.Diagnostics.CodeAnalysis;

namespace Zapateria.Domain.Common;

/// <summary>
/// Resultado de una operación de negocio: éxito o un <see cref="Common.Error"/>.
/// Los errores esperados (reglas que no se cumplen) viajan aquí, no como excepciones.
/// </summary>
public class Resultado
{
    protected Resultado(Error? error) => Error = error;

    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool EsExito => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool EsFalla => Error is not null;

    public static Resultado Exito() => new(null);

    public static Resultado Falla(Error error) => new(error);

    public static implicit operator Resultado(Error error) => Falla(error);
}

/// <summary>Resultado que, si tuvo éxito, trae un valor.</summary>
public sealed class Resultado<T> : Resultado
{
    private readonly T? _valor;

    private Resultado(T valor) : base(null) => _valor = valor;

    private Resultado(Error error) : base(error)
    {
    }

    public T Valor => EsExito
        ? _valor!
        : throw new InvalidOperationException("No se puede leer el valor de un resultado fallido.");

    public static Resultado<T> Exito(T valor) => new(valor);

    public static new Resultado<T> Falla(Error error) => new(error);

    public static implicit operator Resultado<T>(T valor) => Exito(valor);

    public static implicit operator Resultado<T>(Error error) => Falla(error);
}
