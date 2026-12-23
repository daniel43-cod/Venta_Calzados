namespace Zapateria.Domain.Seguridad;

/// <summary>
/// Copia en la base de un permiso del catálogo (<see cref="Permisos.Catalogo"/>).
/// Solo la escribe la API al iniciar; por eso no lleva id ni columnas de auditoría.
/// </summary>
public sealed class Permiso
{
    private Permiso()
    {
    }

    public Permiso(DefinicionPermiso definicion)
    {
        Codigo = definicion.Codigo;
        Actualizar(definicion);
    }

    public string Codigo { get; private set; } = string.Empty;
    public string Modulo { get; private set; } = string.Empty;
    public string Descripcion { get; private set; } = string.Empty;

    public void Actualizar(DefinicionPermiso definicion)
    {
        Modulo = definicion.Modulo;
        Descripcion = definicion.Descripcion;
    }
}
