using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Zapateria.Application.Abstracciones;
using Zapateria.Domain.Common;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Infrastructure.Persistence;

/// <summary>
/// Llena creado_en/creado_por y actualizado_en/actualizado_por de toda <see cref="Entidad"/> al guardar.
/// Un rol también queda como actualizado cuando cambian sus permisos.
/// </summary>
internal sealed class AuditoriaInterceptor(TimeProvider reloj, IUsuarioActual usuarioActual) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (eventData.Context is { } contexto)
        {
            Auditar(contexto.ChangeTracker);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        if (eventData.Context is { } contexto)
        {
            Auditar(contexto.ChangeTracker);
        }

        return base.SavingChanges(eventData, result);
    }

    private void Auditar(ChangeTracker cambios)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var quien = usuarioActual.Id;

        MarcarRolesConPermisosCambiados(cambios);

        foreach (var entrada in cambios.Entries<Entidad>())
        {
            switch (entrada.State)
            {
                case EntityState.Added:
                    entrada.Entity.CreadoEn = ahora;
                    entrada.Entity.CreadoPor = quien;
                    break;
                case EntityState.Modified:
                    entrada.Entity.ActualizadoEn = ahora;
                    entrada.Entity.ActualizadoPor = quien;
                    break;
            }
        }
    }

    private static void MarcarRolesConPermisosCambiados(ChangeTracker cambios)
    {
        var rolesCambiados = cambios.Entries<RolPermiso>()
            .Where(e => e.State is EntityState.Added or EntityState.Deleted)
            .Select(e => e.Entity.RolId)
            .ToHashSet();

        foreach (var rol in cambios.Entries<Rol>().Where(e => e.State == EntityState.Unchanged && rolesCambiados.Contains(e.Entity.Id)))
        {
            rol.State = EntityState.Modified;
        }
    }
}
