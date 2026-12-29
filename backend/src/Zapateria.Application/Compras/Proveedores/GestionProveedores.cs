using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Comun;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;

namespace Zapateria.Application.Compras.Proveedores;

/// <summary>Listar, crear, editar, activar y desactivar proveedores (permiso <c>compras.gestionar</c>).</summary>
public sealed class GestionProveedores(IZapateriaDbContext db)
{
    /// <summary>El nombre es citext (sin distinguir mayúsculas); el NIT se busca normalizado, como se guarda.</summary>
    public Task<Pagina<ProveedorResumen>> ListarAsync(ConsultaProveedores consulta, CancellationToken cancellationToken)
    {
        var proveedores = db.Proveedores.AsNoTracking();
        if (consulta.Activo is { } activo)
        {
            proveedores = proveedores.Where(p => p.Activo == activo);
        }

        if (Paginacion.NormalizarBusqueda(consulta.Busqueda) is { } texto)
        {
            var nit = Nit.Normalizar(texto) ?? texto;
            proveedores = proveedores.Where(p =>
                p.Nombre.Contains(texto)
                || (p.Nit != null && p.Nit.Contains(nit))
                || (p.Telefono != null && p.Telefono.Contains(texto)));
        }

        return proveedores
            .OrderBy(p => p.Nombre).ThenBy(p => p.Id)
            .Select(p => new ProveedorResumen(p.Id, p.Nombre, p.Nit, p.Telefono, p.Correo, p.Direccion, p.Activo))
            .PaginarAsync(consulta, cancellationToken);
    }

    public async Task<Resultado<ProveedorResumen>> CrearAsync(SolicitudProveedor solicitud, CancellationToken cancellationToken)
    {
        if (await NombreEnUsoAsync(solicitud.Nombre, exceptoId: null, cancellationToken))
        {
            return ErroresProveedores.NombreRepetido;
        }

        var proveedor = new Proveedor(Datos(solicitud));
        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(proveedor);
    }

    public async Task<Resultado<ProveedorResumen>> ActualizarAsync(long id, SolicitudProveedor solicitud, CancellationToken cancellationToken)
    {
        var proveedor = await db.Proveedores.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (proveedor is null)
        {
            return ErroresProveedores.NoEncontrado;
        }

        if (await NombreEnUsoAsync(solicitud.Nombre, id, cancellationToken))
        {
            return ErroresProveedores.NombreRepetido;
        }

        proveedor.Actualizar(Datos(solicitud));
        await db.SaveChangesAsync(cancellationToken);
        return Resumen(proveedor);
    }

    /// <summary>Desactivar no toca sus compras; solo deja de ofrecerse al registrar compras nuevas.</summary>
    public async Task<Resultado<ProveedorResumen>> CambiarEstadoAsync(long id, bool activo, CancellationToken cancellationToken)
    {
        var proveedor = await db.Proveedores.SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (proveedor is null)
        {
            return ErroresProveedores.NoEncontrado;
        }

        if (activo)
        {
            proveedor.Activar();
        }
        else
        {
            proveedor.Desactivar();
        }

        await db.SaveChangesAsync(cancellationToken);
        return Resumen(proveedor);
    }

    /// <summary>Revisa antes de guardar para responder un mensaje claro; la base también lo protege con un índice único.</summary>
    private Task<bool> NombreEnUsoAsync(string nombre, long? exceptoId, CancellationToken cancellationToken)
    {
        var limpio = nombre.Trim();
        return db.Proveedores.AnyAsync(p => p.Nombre == limpio && p.Id != exceptoId, cancellationToken);
    }

    private static DatosProveedor Datos(SolicitudProveedor s) => new(s.Nombre, s.Nit, s.Telefono, s.Correo, s.Direccion);

    private static ProveedorResumen Resumen(Proveedor p) => new(p.Id, p.Nombre, p.Nit, p.Telefono, p.Correo, p.Direccion, p.Activo);
}
