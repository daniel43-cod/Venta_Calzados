using Microsoft.AspNetCore.Identity;
using Zapateria.Application.Abstracciones;

namespace Zapateria.Infrastructure.Seguridad;

/// <summary>Hash de contraseñas con el PasswordHasher de ASP.NET Core Identity (PBKDF2 con sal aleatoria).</summary>
internal sealed class HasherContrasenas : IHasherContrasenas
{
    /// <summary>El PasswordHasher pide un "usuario" pero no lo usa; este marcador evita pasar null.</summary>
    private sealed class SinUsuario;

    private static readonly SinUsuario Marcador = new();
    private static readonly PasswordHasher<SinUsuario> Hasher = new();

    /// <summary>Hash de una contraseña aleatoria: se verifica contra él cuando el usuario no existe, para gastar el mismo tiempo.</summary>
    private static readonly Lazy<string> HashFicticio = new(() => Hasher.HashPassword(Marcador, Guid.NewGuid().ToString("N")));

    public string Calcular(string contrasena) => Hasher.HashPassword(Marcador, contrasena);

    public VerificacionContrasena Verificar(string? hash, string contrasena)
    {
        if (hash is null)
        {
            Hasher.VerifyHashedPassword(Marcador, HashFicticio.Value, contrasena);
            return VerificacionContrasena.Incorrecta;
        }

        return Hasher.VerifyHashedPassword(Marcador, hash, contrasena) switch
        {
            PasswordVerificationResult.Success => VerificacionContrasena.Correcta,
            PasswordVerificationResult.SuccessRehashNeeded => VerificacionContrasena.CorrectaRequiereRehash,
            _ => VerificacionContrasena.Incorrecta,
        };
    }
}
