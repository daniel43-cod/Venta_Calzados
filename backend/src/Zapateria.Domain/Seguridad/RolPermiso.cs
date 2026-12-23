namespace Zapateria.Domain.Seguridad;

/// <summary>Permiso asignado a un rol (tabla <c>rol_permisos</c>).</summary>
public sealed class RolPermiso
{
    private RolPermiso()
    {
    }

    internal RolPermiso(string permisoCodigo) => PermisoCodigo = permisoCodigo;

    public long RolId { get; private set; }
    public string PermisoCodigo { get; private set; } = string.Empty;
}
