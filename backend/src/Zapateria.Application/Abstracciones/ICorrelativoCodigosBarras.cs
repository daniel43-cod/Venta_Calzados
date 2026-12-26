namespace Zapateria.Application.Abstracciones;

/// <summary>Entrega el siguiente número para armar un código de barras interno (una secuencia de la base de datos).</summary>
public interface ICorrelativoCodigosBarras
{
    Task<long> SiguienteAsync(CancellationToken cancellationToken);
}
