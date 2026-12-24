namespace Zapateria.Application.Usuarios.Autenticacion;

/// <summary>Parámetros de la sesión (sección "Sesion" de appsettings.json). No son secretos.</summary>
public sealed class OpcionesSesion
{
    public const string Seccion = "Sesion";

    /// <summary>Intentos fallidos seguidos antes de bloquear la cuenta.</summary>
    public int IntentosMaximos { get; init; } = 5;

    public int MinutosBloqueo { get; init; } = 15;

    public int DiasVigenciaRefresco { get; init; } = 7;

    /// <summary>
    /// Si llega un token de renovación ya rotado hace menos de esto, se rechaza sin más
    /// (dos pestañas renovando a la vez). Si llega después, se considera robado y se cierran todas las sesiones.
    /// </summary>
    public int SegundosGraciaReuso { get; init; } = 30;

    /// <summary>Cuánto se recuerdan en memoria los permisos de un usuario antes de volver a la base.</summary>
    public int MinutosCachePermisos { get; init; } = 5;
}
