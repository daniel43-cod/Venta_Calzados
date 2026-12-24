using Zapateria.Domain.Common;

namespace Zapateria.Application.Usuarios.Autenticacion;

public static class ErroresSesion
{
    /// <summary>El mismo mensaje si el usuario no existe o si la contraseña no coincide: no se revela cuál de los dos falló.</summary>
    public static readonly Error CredencialesInvalidas = Error.NoAutorizado(
        "sesion.credenciales_invalidas",
        "Usuario o contraseña incorrectos.");

    public static readonly Error CuentaInactiva = Error.Prohibido(
        "sesion.cuenta_inactiva",
        "Tu cuenta o tu rol están desactivados. Habla con un administrador.");

    public static readonly Error SesionInvalida = Error.NoAutorizado(
        "sesion.invalida",
        "Tu sesión terminó. Inicia sesión de nuevo.");

    public static readonly Error ContrasenaActualIncorrecta = Error.Validacion(
        "sesion.contrasena_actual_incorrecta",
        "La contraseña actual no es correcta.");

    /// <summary>Mensaje corto a propósito: no dice cuánto falta ni por qué, para no orientar a quien prueba contraseñas.</summary>
    public static readonly Error CuentaBloqueada = Error.Prohibido(
        "sesion.cuenta_bloqueada",
        "No tienes acceso.");
}
