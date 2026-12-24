using System.Text;

namespace Zapateria.Api.Comandos;

/// <summary>Pide una contraseña por consola. Abstracto para poder probar el comando sin teclado.</summary>
public interface ILectorContrasena
{
    /// <summary>Muestra el mensaje y devuelve lo escrito, o null si la entrada terminó.</summary>
    string? Leer(string mensaje);
}

/// <summary>
/// Lee la contraseña sin mostrarla: cada tecla se intercepta y no se repite en pantalla.
/// Si la entrada viene redirigida (un script), la lee como una línea; tampoco se muestra.
/// </summary>
public sealed class LectorContrasenaConsola : ILectorContrasena
{
    public string? Leer(string mensaje)
    {
        Console.Write(mensaje);
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine();
        }

        var texto = new StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return texto.ToString();
            }

            if (tecla.Key == ConsoleKey.Backspace)
            {
                if (texto.Length > 0) texto.Length--;
                continue;
            }

            if (!char.IsControl(tecla.KeyChar))
            {
                texto.Append(tecla.KeyChar);
            }
        }
    }
}
