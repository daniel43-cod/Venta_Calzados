using Zapateria.Application.Usuarios.Recuperacion;

namespace Zapateria.Api.Comandos;

/// <summary>
/// Comando de servidor <c>restablecer-superadmin</c>: el desarrollador recupera la cuenta del dueño
/// cuando olvidó su contraseña. Se corre en la máquina donde vive la API, nunca desde el navegador:
/// <c>dotnet run --project src/Zapateria.Api -- restablecer-superadmin</c>.
/// </summary>
public sealed class ComandoRestablecerSuperadmin(RestablecerSuperadmin caso, ILectorContrasena lector, TextWriter salida)
{
    public const string Nombre = "restablecer-superadmin";

    public const int CodigoExito = 0;
    public const int CodigoError = 1;

    public static bool SePidio(string[] args) => args.Length > 0 && string.Equals(args[0], Nombre, StringComparison.Ordinal);

    public async Task<int> EjecutarAsync(CancellationToken cancellationToken)
    {
        await salida.WriteLineAsync("Restablecer la contraseña del superadministrador. La contraseña no se muestra mientras la escribes.");

        var contrasena = lector.Leer("Contraseña nueva: ");
        var confirmacion = lector.Leer("Repítela: ");
        if (contrasena is null || confirmacion is null)
        {
            await salida.WriteLineAsync("Se canceló: no se recibió la contraseña.");
            return CodigoError;
        }

        if (!string.Equals(contrasena, confirmacion, StringComparison.Ordinal))
        {
            await salida.WriteLineAsync("Las contraseñas no coinciden. No se cambió nada.");
            return CodigoError;
        }

        var resultado = await caso.EjecutarAsync(new SolicitudRestablecerSuperadmin(contrasena), cancellationToken);
        if (resultado.EsFalla)
        {
            await salida.WriteLineAsync($"No se cambió nada: {resultado.Error.Mensaje}");
            return CodigoError;
        }

        await salida.WriteLineAsync("Listo. La contraseña cambió, se quitó el bloqueo y se cerraron todas sus sesiones.");
        return CodigoExito;
    }

    /// <summary>Corre el comando con los servicios de la API ya armados y devuelve el código de salida del proceso.</summary>
    public static async Task<int> EjecutarAsync(IServiceProvider servicios, CancellationToken cancellationToken)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var comando = new ComandoRestablecerSuperadmin(
            alcance.ServiceProvider.GetRequiredService<RestablecerSuperadmin>(),
            new LectorContrasenaConsola(),
            Console.Out);
        return await comando.EjecutarAsync(cancellationToken);
    }
}
