using System.Net;
using System.Net.Http.Json;
using Zapateria.Application.Catalogo.Basicos;
using Zapateria.Application.Comun;

namespace Zapateria.Tests.Integracion;

/// <summary>Marcas, categorías, colores y tallas por la API: permisos, validación, unicidad y estado.</summary>
public class CatalogoApiTests(PostgresFixture postgres) : GestionApiDePrueba(postgres)
{
    [Fact]
    public async Task Se_crea_edita_y_desactiva_una_marca()
    {
        var dueno = await ClienteConSesionAsync();

        var creada = await dueno.PostAsJsonAsync("/api/marcas", new SolicitudNombre("  Nike "), Json, CancellationToken);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        var marca = await LeerAsync<ElementoCatalogo>(creada);
        Assert.Equal("Nike", marca.Nombre);
        Assert.Equal($"/api/marcas/{marca.Id}", creada.Headers.Location?.OriginalString);

        var editada = await dueno.PutAsJsonAsync($"/api/marcas/{marca.Id}", new SolicitudNombre("Nike Air"), Json, CancellationToken);
        Assert.Equal("Nike Air", (await LeerAsync<ElementoCatalogo>(editada)).Nombre);

        var desactivada = await dueno.PutAsJsonAsync($"/api/marcas/{marca.Id}/estado", new SolicitudEstado(false), Json, CancellationToken);
        Assert.False((await LeerAsync<ElementoCatalogo>(desactivada)).Activo);

        var activas = await dueno.GetFromJsonAsync<Pagina<ElementoCatalogo>>("/api/marcas?activo=true", Json, CancellationToken);
        Assert.DoesNotContain(activas!.Elementos, m => m.Id == marca.Id);
    }

    [Theory]
    [InlineData("/api/marcas", "marca.nombre_repetido")]
    [InlineData("/api/categorias", "categoria.nombre_repetido")]
    public async Task El_nombre_es_unico_sin_distinguir_mayusculas(string ruta, string codigo)
    {
        var dueno = await ClienteConSesionAsync();
        (await dueno.PostAsJsonAsync(ruta, new SolicitudNombre("Deportivo"), Json, CancellationToken)).EnsureSuccessStatusCode();

        var repetida = await dueno.PostAsJsonAsync(ruta, new SolicitudNombre("DEPORTIVO"), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, repetida.StatusCode);
        Assert.Equal(codigo, (await LeerAsync<Problema>(repetida)).Codigo);
    }

    [Fact]
    public async Task Un_nombre_vacio_responde_400_con_el_campo()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await dueno.PostAsJsonAsync("/api/categorias", new SolicitudNombre("  "), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("nombre", (await LeerAsync<Problema>(respuesta)).Errors!.Keys);
    }

    [Fact]
    public async Task Quien_solo_ve_productos_lista_el_catalogo_pero_no_lo_cambia()
    {
        var (vendedor, _) = await UsuarioConSesionAsync("vendedora", "Vendedor");

        var lista = await vendedor.GetAsync("/api/colores", CancellationToken);
        var creacion = await vendedor.PostAsJsonAsync("/api/marcas", new SolicitudNombre("Adidas"), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, lista.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, creacion.StatusCode);
    }

    [Fact]
    public async Task Sin_sesion_no_se_ve_el_catalogo()
    {
        var respuesta = await NuevoCliente().GetAsync("/api/tallas", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task El_color_normaliza_abreviatura_y_hex_y_no_repite_abreviatura()
    {
        var dueno = await ClienteConSesionAsync();

        var creado = await dueno.PostAsJsonAsync("/api/colores", new SolicitudColor("Mostaza", "mos", "#c9a227"), Json, CancellationToken);
        var color = await LeerAsync<ColorResumen>(creado);
        var repetido = await dueno.PostAsJsonAsync("/api/colores", new SolicitudColor("Mostaza claro", "MOS", null), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        Assert.Equal(("MOS", "#C9A227"), (color.Abreviatura, color.Hex));
        Assert.Equal("color.abreviatura_repetida", (await LeerAsync<Problema>(repetido)).Codigo);
    }

    [Fact]
    public async Task Un_hex_no_valido_responde_400()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await dueno.PostAsJsonAsync("/api/colores", new SolicitudColor("Turquesa", "TUR", "azul"), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("hex", (await LeerAsync<Problema>(respuesta)).Errors!.Keys);
    }

    [Fact]
    public async Task Las_tallas_se_listan_de_menor_a_mayor()
    {
        var dueno = await ClienteConSesionAsync();

        var tallas = await dueno.GetFromJsonAsync<Pagina<TallaResumen>>("/api/tallas", Json, CancellationToken);
        var talla40 = await dueno.GetFromJsonAsync<Pagina<TallaResumen>>("/api/tallas?busqueda=40", Json, CancellationToken);

        Assert.Equal(30, tallas!.Total);
        Assert.Equal(Enumerable.Range(17, 30), tallas.Elementos.Select(t => t.Numero));
        Assert.Equal(40, Assert.Single(talla40!.Elementos).Numero);
    }

    [Fact]
    public async Task Una_talla_repetida_responde_409()
    {
        var dueno = await ClienteConSesionAsync();

        var nueva = await dueno.PostAsJsonAsync("/api/tallas", new SolicitudTalla(47), Json, CancellationToken);
        var repetida = await dueno.PostAsJsonAsync("/api/tallas", new SolicitudTalla(40), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.Created, nueva.StatusCode);
        Assert.Equal(47, (await LeerAsync<TallaResumen>(nueva)).Numero);
        Assert.Equal("talla.repetida", (await LeerAsync<Problema>(repetida)).Codigo);
    }

    [Theory]
    [InlineData("40.5")]
    [InlineData("0")]
    [InlineData("61")]
    public async Task Una_talla_con_decimales_o_fuera_de_rango_responde_400(string numero)
    {
        var dueno = await ClienteConSesionAsync();
        using var cuerpo = new StringContent($"{{\"numero\":{numero}}}", System.Text.Encoding.UTF8, "application/json");

        var respuesta = await dueno.PostAsync("/api/tallas", cuerpo, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Cambiar_estado_de_lo_que_no_existe_responde_404()
    {
        var dueno = await ClienteConSesionAsync();

        var respuesta = await dueno.PutAsJsonAsync("/api/colores/999999/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
