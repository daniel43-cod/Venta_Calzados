using Zapateria.Domain.Common;
using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Inventario;

/// <summary>
/// Ajuste de una talla (permiso <c>inventario.ajustar</c>), en su propia transacción con la existencia bloqueada: así un
/// conteo calcula la diferencia contra la cantidad real del momento, aunque otra persona venda a la vez.
/// </summary>
public sealed class RegistrarAjuste(TransaccionesInventario transacciones)
{
    public Task<Resultado<AjusteRegistrado>> EjecutarAsync(long varianteId, SolicitudAjuste solicitud, CancellationToken cancellationToken) =>
        transacciones.EjecutarAsync<AjusteRegistrado>(
            async inventario =>
            {
                var bloqueadas = await inventario.BloquearAsync([varianteId], cancellationToken);
                if (bloqueadas.EsFalla)
                {
                    return ErroresInventario.TallaNoEncontrada;
                }

                var existencia = bloqueadas.Valor.De(varianteId);
                var antes = existencia.Cantidad;
                var ajuste = existencia.Ajustar(solicitud.Tipo, solicitud.Cantidad, solicitud.Motivo);
                return ajuste.EsFalla ? ajuste.Error : new AjusteRegistrado(existencia.Cantidad, existencia.Cantidad - antes);
            },
            cancellationToken);
}
