namespace Zapateria.Domain.Seguridad;

/// <summary>Quién ejecuta una acción de seguridad: su id, su nivel y los permisos efectivos de su rol.</summary>
public sealed record ActorSeguridad(long UsuarioId, TipoRol Tipo, IReadOnlySet<string> Permisos)
{
    public bool Tiene(string permiso) => Permisos.Contains(permiso);
}
