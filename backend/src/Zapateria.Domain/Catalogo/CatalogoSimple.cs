using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>
/// Base de los catálogos que solo tienen nombre y estado (marcas y categorías).
/// El nombre es único sin distinguir mayúsculas; eso lo garantiza la base de datos.
/// </summary>
public abstract class CatalogoSimple : Entidad
{
    public const int NombreLongitudMaxima = 60;

    protected CatalogoSimple()
    {
    }

    protected CatalogoSimple(string nombre)
    {
        Nombre = nombre.Trim();
        Activo = true;
    }

    public string Nombre { get; private set; } = string.Empty;
    public bool Activo { get; private set; }

    public void Renombrar(string nombre) => Nombre = nombre.Trim();

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;
}

/// <summary>Marca del calzado (por ejemplo, Nike).</summary>
public sealed class Marca : CatalogoSimple
{
    private Marca()
    {
    }

    public Marca(string nombre) : base(nombre)
    {
    }
}

/// <summary>Categoría del calzado (por ejemplo, deportivo, formal, sandalia).</summary>
public sealed class Categoria : CatalogoSimple
{
    private Categoria()
    {
    }

    public Categoria(string nombre) : base(nombre)
    {
    }
}
