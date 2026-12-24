namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Nivel del rol en la jerarquía. El valor numérico ordena los niveles:
/// solo se gestiona a usuarios y roles de nivel inferior.
/// </summary>
public enum TipoRol
{
    Normal = 1,
    Admin = 2,
    Superadmin = 3,
}
