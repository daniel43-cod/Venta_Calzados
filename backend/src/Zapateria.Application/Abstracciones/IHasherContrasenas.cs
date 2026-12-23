namespace Zapateria.Application.Abstracciones;

public enum VerificacionContrasena
{
    Incorrecta,
    Correcta,

    /// <summary>Correcta, pero el hash usa parámetros viejos y conviene recalcularlo.</summary>
    CorrectaRequiereRehash,
}

/// <summary>Calcula y verifica hashes de contraseña. La contraseña en texto nunca se guarda ni se registra.</summary>
public interface IHasherContrasenas
{
    string Calcular(string contrasena);

    /// <summary>
    /// Verifica la contraseña. Si <paramref name="hash"/> es nulo (el usuario no existe), hace el mismo trabajo
    /// contra un hash ficticio y responde Incorrecta: así el tiempo de respuesta no revela si el usuario existe.
    /// </summary>
    VerificacionContrasena Verificar(string? hash, string contrasena);
}
