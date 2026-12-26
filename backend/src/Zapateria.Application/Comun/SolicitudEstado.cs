namespace Zapateria.Application.Comun;

/// <summary>Activar o desactivar algo (usuarios, roles, catálogos, productos, variantes). Nada se borra.</summary>
public sealed record SolicitudEstado(bool Activo);
