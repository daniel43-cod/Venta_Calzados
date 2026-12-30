using Microsoft.Extensions.Options;
using Zapateria.Application.Inventario.Revision;
using Zapateria.Domain.Common;

namespace Zapateria.Api.Tareas;

/// <summary>
/// Revisa el inventario cada noche a la hora configurada (2:00 en Guatemala). Si la API estaba apagada a esa hora y la
/// última revisión es vieja, revisa al arrancar. Un error se registra en el log y no detiene la API: se intenta la
/// noche siguiente.
/// </summary>
internal sealed class RevisionNocturnaInventario(
    IServiceScopeFactory alcances,
    TimeProvider reloj,
    IOptions<OpcionesRevisionInventario> opciones,
    ILogger<RevisionNocturnaInventario> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var configuracion = opciones.Value;
        if (!configuracion.Activa)
        {
            return;
        }

        if (await TocaAlArrancarAsync(configuracion, stoppingToken))
        {
            await RevisarAsync(stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var ahora = reloj.GetUtcNow();
            var siguiente = HoraGuatemala.ProximaHora(ahora, configuracion.Hora);
            log.LogInformation("Próxima revisión del inventario: {Siguiente:u}", siguiente);
            await Task.Delay(siguiente - ahora, reloj, stoppingToken);
            await RevisarAsync(stoppingToken);
        }
    }

    private async Task<bool> TocaAlArrancarAsync(OpcionesRevisionInventario configuracion, CancellationToken cancellationToken)
    {
        try
        {
            await using var alcance = alcances.CreateAsyncScope();
            var ultima = await alcance.ServiceProvider.GetRequiredService<ConsultaRevisiones>().FechaUltimaAsync(cancellationToken);
            return ultima is null || reloj.GetUtcNow().UtcDateTime - ultima.Value > TimeSpan.FromHours(configuracion.HorasMaximasSinRevisar);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.LogError(error, "No se pudo consultar la última revisión del inventario; se revisará a la hora de siempre");
            return false;
        }
    }

    private async Task RevisarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var alcance = alcances.CreateAsyncScope();
            var revision = await alcance.ServiceProvider.GetRequiredService<RevisarInventario>().EjecutarAsync(true, cancellationToken);
            if (revision.Diferencias.Count == 0)
            {
                log.LogInformation("Inventario revisado: {Tallas} tallas, todo cuadra", revision.TallasRevisadas);
            }
            else
            {
                log.LogWarning(
                    "Inventario revisado: {Diferencias} de {Tallas} tallas no cuadran (revisión {Id})",
                    revision.Diferencias.Count, revision.TallasRevisadas, revision.Id);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            log.LogError(error, "No se pudo revisar el inventario; se intentará en la próxima revisión");
        }
    }
}
