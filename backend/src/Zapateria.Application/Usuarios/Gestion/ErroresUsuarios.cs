using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Gestion;

public static class ErroresUsuarios
{
    /// <summary>También se responde así cuando el usuario existe pero quien pregunta no puede verlo (no se revela que existe).</summary>
    public static readonly Error NoEncontrado = Error.NoEncontrado("usuario.no_encontrado", "No se encontró el usuario.");

    public static readonly Error NombreUsuarioEnUso = Error.Conflicto(
        "usuario.nombre_usuario_en_uso", "Ese nombre de usuario ya está en uso.");

    public static readonly Error TelefonoEnUso = Error.Conflicto(
        "usuario.telefono_en_uso", "Ese teléfono ya está registrado en otro usuario.");

    public static readonly Error RolInexistente = Error.Validacion(
        "usuario.rol_inexistente", "El rol elegido no existe.");
}
