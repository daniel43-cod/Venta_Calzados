namespace Zapateria.Application.Abstracciones;

/// <summary>Usuario que hace la petición actual; vacío cuando actúa el sistema (por ejemplo, al iniciar).</summary>
public interface IUsuarioActual
{
    long? Id { get; }
}
