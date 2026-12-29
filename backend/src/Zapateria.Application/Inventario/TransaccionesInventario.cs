using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;
using Zapateria.Domain.Inventario;

namespace Zapateria.Application.Inventario;

/// <summary>
/// Toda operación que mueve inventario (confirmar o anular una compra, un ajuste y, después, una venta) pasa por aquí.
/// En una sola transacción: la operación lee y bloquea lo que necesita, cambia las existencias y su documento, y al
/// final se guardan los movimientos que anotaron las existencias. Si la operación falla, no se guarda nada.
/// </summary>
public sealed class TransaccionesInventario(IZapateriaDbContext db, IBloqueoExistencias bloqueo)
{
    /// <summary>
    /// Orden de bloqueo para evitar bloqueos cruzados: primero el documento (por ejemplo, la compra), luego las
    /// existencias con <see cref="IInventarioEnTransaccion.BloquearAsync"/>. Si falla, el contexto queda con cambios a
    /// medias: quien llama devuelve el error y no vuelve a guardar (cada petición usa su propio contexto).
    /// </summary>
    public async Task<Resultado<T>> EjecutarAsync<T>(
        Func<IInventarioEnTransaccion, Task<Resultado<T>>> operacion, CancellationToken cancellationToken)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        var enCurso = new InventarioEnTransaccion(bloqueo);

        var resultado = await operacion(enCurso);
        if (!resultado.EsExito)
        {
            return resultado; // al soltar la transacción sin confirmar, PostgreSQL la deshace
        }

        foreach (var movimiento in enCurso.TomarMovimientosNuevos())
        {
            db.MovimientosInventario.Add(movimiento);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return resultado;
    }

    private sealed class InventarioEnTransaccion(IBloqueoExistencias bloqueo) : IInventarioEnTransaccion
    {
        private readonly List<Existencia> _bloqueadas = [];

        public async Task<Resultado<ExistenciasBloqueadas>> BloquearAsync(
            IReadOnlyCollection<long> varianteIds, CancellationToken cancellationToken)
        {
            var ids = varianteIds.Distinct().ToList();
            var existencias = await bloqueo.BloquearAsync(ids, cancellationToken);
            if (existencias.Count != ids.Count)
            {
                return ErroresInventario.VarianteNoEncontrada;
            }

            _bloqueadas.AddRange(existencias);
            return new ExistenciasBloqueadas(existencias);
        }

        public IEnumerable<MovimientoInventario> TomarMovimientosNuevos() => _bloqueadas.SelectMany(e => e.TomarMovimientosNuevos());
    }
}

/// <summary>Lo que recibe una operación de inventario dentro de su transacción.</summary>
public interface IInventarioEnTransaccion
{
    /// <summary>Bloquea las existencias de esas tallas; falla si alguna talla no existe.</summary>
    Task<Resultado<ExistenciasBloqueadas>> BloquearAsync(IReadOnlyCollection<long> varianteIds, CancellationToken cancellationToken);
}

/// <summary>Las existencias ya bloqueadas, por talla (id de la variante).</summary>
public sealed class ExistenciasBloqueadas(IReadOnlyList<Existencia> existencias)
{
    private readonly Dictionary<long, Existencia> _porVariante = existencias.ToDictionary(e => e.ProductoVarianteId);

    /// <summary>Pedir una talla que no se bloqueó es un error de programación.</summary>
    public Existencia De(long varianteId) =>
        _porVariante.TryGetValue(varianteId, out var existencia)
            ? existencia
            : throw new InvalidOperationException($"La talla {varianteId} no se bloqueó en esta transacción.");
}
