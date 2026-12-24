using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Roles;

public static class ErroresRoles
{
    /// <summary>También cuando el rol existe pero es de un nivel que quien pregunta no gestiona.</summary>
    public static readonly Error NoEncontrado = Error.NoEncontrado("rol.no_encontrado", "No se encontró el rol.");

    public static readonly Error NombreEnUso = Error.Conflicto("rol.nombre_en_uso", "Ya existe un rol con ese nombre.");
}
