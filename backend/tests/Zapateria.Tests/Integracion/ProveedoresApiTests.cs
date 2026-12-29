using System.Net;
using System.Net.Http.Json;
using Zapateria.Application.Comun;
using Zapateria.Application.Compras.Proveedores;

namespace Zapateria.Tests.Integracion;

/// <summary>Proveedores por la API: datos limpios, nombre único, NIT con verificador (repetible), búsqueda, estado y permiso.</summary>
public class ProveedoresApiTests(PostgresFixture postgres) : GestionApiDePrueba(postgres)
{
    private const string Ruta = "/api/proveedores";

    [Fact]
    public async Task Se_crea_activo_con_el_nit_limpio_y_lo_opcional_vacio()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearAsync(dueno, new SolicitudProveedor(" Calzado El Sol ", "576937-k", "55551234", " ", null));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var proveedor = await LeerAsync<ProveedorResumen>(respuesta);
        Assert.Equal($"{Ruta}/{proveedor.Id}", respuesta.Headers.Location?.OriginalString);
        Assert.Equal(("Calzado El Sol", "576937K", "55551234", (string?)null, true), (proveedor.Nombre, proveedor.Nit, proveedor.Telefono, proveedor.Correo, proveedor.Activo));
    }

    [Fact]
    public async Task El_nombre_no_se_repite_sin_distinguir_mayusculas_pero_el_nit_si()
    {
        var dueno = await ClienteConSesionAsync();
        (await CrearAsync(dueno, new SolicitudProveedor("Calzado El Sol", "576937K", null, null, null))).EnsureSuccessStatusCode();

        var mismoNombre = await CrearAsync(dueno, new SolicitudProveedor("CALZADO el sol", null, null, null, null));
        var mismoNit = await CrearAsync(dueno, new SolicitudProveedor("Calzado El Sol Cobán", "576937-K", null, null, null));

        Assert.Equal(HttpStatusCode.Conflict, mismoNombre.StatusCode);
        Assert.Equal("proveedor.nombre_repetido", (await LeerAsync<Problema>(mismoNombre)).Codigo);
        Assert.Equal(HttpStatusCode.Created, mismoNit.StatusCode);
    }

    [Theory]
    [InlineData("", null, null, "Nombre")]
    [InlineData("El Sol", "576937-9", null, "Nit")]
    [InlineData("El Sol", null, "5555-1234", "Telefono")]
    [InlineData("El Sol", null, "5555123", "Telefono")]
    public async Task El_servidor_valida_nombre_nit_y_telefono(string nombre, string? nit, string? telefono, string campo)
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearAsync(dueno, new SolicitudProveedor(nombre, nit, telefono, null, null));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains(campo, (await LeerAsync<Problema>(respuesta)).Errors!.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ventas")]
    [InlineData("ventas@elsol")]
    [InlineData("ventas @elsol.com")]
    public async Task El_servidor_valida_el_correo(string correo)
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await CrearAsync(dueno, new SolicitudProveedor("El Sol", null, null, correo, null));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("Correo", (await LeerAsync<Problema>(respuesta)).Errors!.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("sol")]
    [InlineData("576937-k")]
    [InlineData("5555")]
    public async Task Se_busca_por_nombre_nit_o_telefono(string busqueda)
    {
        var dueno = await ClienteConSesionAsync();
        (await CrearAsync(dueno, new SolicitudProveedor("Calzado El Sol", "576937K", "55551234", null, null))).EnsureSuccessStatusCode();
        (await CrearAsync(dueno, new SolicitudProveedor("Distribuidora Luna", null, null, null, null))).EnsureSuccessStatusCode();

        var pagina = await ListarAsync(dueno, $"?busqueda={Uri.EscapeDataString(busqueda)}");

        Assert.Equal(["Calzado El Sol"], pagina.Elementos.Select(p => p.Nombre));
    }

    [Fact]
    public async Task Se_edita_y_se_desactiva_sin_borrarse()
    {
        var dueno = await ClienteConSesionAsync();
        var creado = await LeerAsync<ProveedorResumen>(await CrearAsync(dueno, new SolicitudProveedor("El Sol", null, null, null, null)));

        var editado = await dueno.PutAsJsonAsync(
            $"{Ruta}/{creado.Id}", new SolicitudProveedor("El Sol S.A.", null, "55551234", "ventas@elsol.com", "Zona 1"), Json, CancellationToken);
        var desactivado = await dueno.PutAsJsonAsync($"{Ruta}/{creado.Id}/estado", new SolicitudEstado(false), Json, CancellationToken);
        var inexistente = await dueno.PutAsJsonAsync($"{Ruta}/999999/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal("El Sol S.A.", (await LeerAsync<ProveedorResumen>(editado)).Nombre);
        Assert.False((await LeerAsync<ProveedorResumen>(desactivado)).Activo);
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        Assert.Equal(["El Sol S.A."], (await ListarAsync(dueno, "?activo=false")).Elementos.Select(p => p.Nombre));
        Assert.Empty((await ListarAsync(dueno, "?activo=true")).Elementos);
    }

    [Fact]
    public async Task El_bodeguero_gestiona_proveedores_y_el_vendedor_no()
    {
        var (bodeguero, _) = await UsuarioConSesionAsync("bodeguero1", "Bodeguero");
        var (vendedor, _) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var delBodeguero = await CrearAsync(bodeguero, new SolicitudProveedor("El Sol", null, null, null, null));
        var delVendedor = await vendedor.GetAsync(Ruta, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, delBodeguero.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delVendedor.StatusCode);
    }

    private static Task<HttpResponseMessage> CrearAsync(HttpClient cliente, SolicitudProveedor solicitud) =>
        cliente.PostAsJsonAsync(Ruta, solicitud, Json, CancellationToken);

    private static async Task<Pagina<ProveedorResumen>> ListarAsync(HttpClient cliente, string consulta) =>
        (await cliente.GetFromJsonAsync<Pagina<ProveedorResumen>>($"{Ruta}{consulta}", Json, CancellationToken))!;
}
