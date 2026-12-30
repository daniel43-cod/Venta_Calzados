using Zapateria.Domain.Common;

namespace Zapateria.Domain.Compras;

/// <summary>Datos de un proveedor, iguales al crear y al editar. Solo el nombre es obligatorio.</summary>
public sealed record DatosProveedor(string Nombre, string? Nit, string? Telefono, string? Correo, string? Direccion);

/// <summary>
/// A quien la tienda le compra calzado. El nombre es único sin distinguir mayúsculas (lo garantiza la base); el NIT se
/// puede repetir (decisión del dueño: por ejemplo, dos sucursales del mismo proveedor). No se borra: se desactiva.
/// Lo opcional que llega en blanco se guarda vacío (null). Los datos llegan ya validados por los casos de uso.
/// </summary>
public sealed class Proveedor : Entidad
{
    public const int NombreLongitudMaxima = 120;
    public const int CorreoLongitudMaxima = 254;
    public const int DireccionLongitudMaxima = 250;

    private Proveedor()
    {
    }

    public Proveedor(DatosProveedor datos)
    {
        Actualizar(datos);
        Activo = true;
    }

    public string Nombre { get; private set; } = string.Empty;
    public string? Nit { get; private set; }
    public string? Telefono { get; private set; }
    public string? Correo { get; private set; }
    public string? Direccion { get; private set; }
    public bool Activo { get; private set; }

    public void Actualizar(DatosProveedor datos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(datos.Nombre);
        Nombre = datos.Nombre.Trim();
        Nit = Common.Nit.Normalizar(datos.Nit);
        Telefono = Opcional(datos.Telefono);
        Correo = Opcional(datos.Correo);
        Direccion = Opcional(datos.Direccion);
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    private static string? Opcional(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
