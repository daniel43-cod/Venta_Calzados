namespace Zapateria.Application.Comun;

/// <summary>Un recurso con identificador, para armar la dirección del recurso creado (201 Created).</summary>
public interface IConId
{
    long Id { get; }
}
