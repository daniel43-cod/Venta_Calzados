using Zapateria.Domain.Common;

namespace Zapateria.Application.Compras.Proveedores;

/// <summary>Errores de los proveedores. El código es estable: el front puede depender de él.</summary>
public static class ErroresProveedores
{
    public static readonly Error NoEncontrado = Error.NoEncontrado("proveedor.no_encontrado", "El proveedor no existe.");

    public static readonly Error NombreRepetido = Error.Conflicto("proveedor.nombre_repetido", "Ya existe un proveedor con ese nombre.");
}
