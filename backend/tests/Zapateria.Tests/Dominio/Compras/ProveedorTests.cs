using Zapateria.Domain.Compras;

namespace Zapateria.Tests.Dominio.Compras;

public class ProveedorTests
{
    [Fact]
    public void Nace_activo_con_sus_datos_limpios()
    {
        var proveedor = new Proveedor(new DatosProveedor("  Calzado El Sol ", "576937-k", " 55551234 ", " ventas@elsol.com ", " Zona 1 "));

        Assert.True(proveedor.Activo);
        Assert.Equal(
            ("Calzado El Sol", "576937K", "55551234", "ventas@elsol.com", "Zona 1"),
            (proveedor.Nombre, proveedor.Nit, proveedor.Telefono, proveedor.Correo, proveedor.Direccion));
    }

    [Fact]
    public void Lo_opcional_en_blanco_queda_vacio()
    {
        var proveedor = new Proveedor(new DatosProveedor("Calzado El Sol", " ", "", null, "  "));

        Assert.Equal((null, null, null, null), (proveedor.Nit, proveedor.Telefono, proveedor.Correo, proveedor.Direccion));
    }

    [Fact]
    public void Editar_reemplaza_los_datos_y_desactivar_no_borra()
    {
        var proveedor = new Proveedor(new DatosProveedor("Calzado El Sol", "576937K", null, null, null));

        proveedor.Actualizar(new DatosProveedor("Calzado El Sol S.A.", null, "55551234", null, null));
        proveedor.Desactivar();

        Assert.Equal(("Calzado El Sol S.A.", null, "55551234", false), (proveedor.Nombre, proveedor.Nit, proveedor.Telefono, proveedor.Activo));
    }
}
