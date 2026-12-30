using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Comun;
using Zapateria.Application.Compras.Registro;
using Zapateria.Application.Inventario;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Compras por la API: el borrador se arma por tallas, al confirmarlo entran los pares con su costo promedio y al
/// anularlo salen (solo con <c>compras.anular</c> y si todavía están todos).
/// </summary>
public class ComprasApiTests(PostgresFixture postgres, RustfsFixture rustfs) : GestionApiDePrueba(postgres)
{
    private const string Ruta = "/api/compras";

    /// <summary>Solo para firmar las URL de las miniaturas; ninguna prueba sube fotos.</summary>
    protected override Dictionary<string, string?> ConfiguracionAlmacenamiento() => rustfs.Configuracion($"prueba-{Guid.NewGuid():N}");

    [Fact]
    public async Task El_borrador_nace_numerado_con_el_documento_limpio()
    {
        var dueno = await ClienteConSesionAsync();
        var proveedorId = await CrearProveedorAsync();

        var respuesta = await CrearCompraAsync(dueno, new SolicitudCompra(proveedorId, Hoy(), " F-120 "));
        var segunda = await LeerAsync<CompraCompleta>(await CrearCompraAsync(dueno, new SolicitudCompra(proveedorId, Hoy(), null)));

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var compra = await LeerAsync<CompraCompleta>(respuesta);
        Assert.Equal($"{Ruta}/{compra.Id}", respuesta.Headers.Location?.OriginalString);
        Assert.Equal(("C-000001", "F-120", EstadoCompra.Borrador, 0m), (compra.Numero, compra.NumeroDocumento, compra.Estado, compra.Total));
        Assert.Equal("C-000002", segunda.Numero);
    }

    [Fact]
    public async Task Las_tallas_se_agregan_se_cambian_y_se_quitan_con_cantidad_cero()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40, 41);
        var compra = await BorradorAsync(dueno);

        await FijarAsync(dueno, compra.Id, (producto[40], 3, 150m), (producto[41], 2, 160.50m));
        var respuesta = await FijarAsync(dueno, compra.Id, (producto[40], 4, 150m), (producto[41], 0, 0m));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var actualizada = await LeerAsync<CompraCompleta>(respuesta);
        var linea = Assert.Single(actualizada.Tallas);
        Assert.Equal(("Runner X", 40, "RX-40", 4, 600m, 100m), (linea.Producto, linea.Talla, linea.Sku, linea.Cantidad, linea.Subtotal, linea.PrecioVenta));
        Assert.Equal((4, 600m), (actualizada.Pares, actualizada.Total));
    }

    [Fact]
    public async Task Una_talla_o_un_producto_desactivado_no_se_compra()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40, 41);
        var compra = await BorradorAsync(dueno);
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE producto_variantes SET activo = false WHERE id = {0}", [producto[41]], CancellationToken));

        var respuesta = await FijarAsync(dueno, compra.Id, (producto[40], 1, 100m), (producto[41], 1, 100m));
        var disponibles = await TallasDisponiblesAsync(dueno, "");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("compra.talla_no_disponible", (await LeerAsync<Problema>(respuesta)).Codigo);
        Assert.Equal([40], Assert.Single(disponibles.Elementos).Tallas.Select(t => t.Talla));
    }

    [Fact]
    public async Task El_servidor_valida_las_tallas()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40);
        var compra = await BorradorAsync(dueno);

        var repetida = await FijarAsync(dueno, compra.Id, (producto[40], 1, 100m), (producto[40], 2, 100m));
        var sinCosto = await FijarAsync(dueno, compra.Id, (producto[40], 1, 0m));
        var demasiados = await FijarAsync(dueno, compra.Id, (producto[40], Compra.CantidadMaximaPorTalla + 1, 100m));

        Assert.All([repetida, sinCosto, demasiados], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
    }

    [Fact]
    public async Task Fecha_futura_y_proveedor_desactivado_se_rechazan()
    {
        var dueno = await ClienteConSesionAsync();
        var proveedorId = await CrearProveedorAsync();
        var inactivo = await CrearProveedorAsync("Calzado El Sol");
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE proveedores SET activo = false WHERE id = {0}", [inactivo], CancellationToken));

        var futura = await CrearCompraAsync(dueno, new SolicitudCompra(proveedorId, Hoy().AddDays(1), null));
        var conInactivo = await CrearCompraAsync(dueno, new SolicitudCompra(inactivo, Hoy(), null));

        Assert.Equal("compra.fecha_futura", (await LeerAsync<Problema>(futura)).Codigo);
        Assert.Equal("compra.proveedor_no_disponible", (await LeerAsync<Problema>(conInactivo)).Codigo);
    }

    [Fact]
    public async Task Confirmar_suma_los_pares_pondera_el_costo_y_liga_el_historial_a_la_compra()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40);
        var primera = await ConfirmadaAsync(dueno, (producto[40], 5, 80m));
        var segunda = await BorradorAsync(dueno);
        await FijarAsync(dueno, segunda.Id, (producto[40], 5, 120m));

        var respuesta = await dueno.PostAsync($"{Ruta}/{segunda.Id}/confirmacion", null, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var confirmada = await LeerAsync<CompraCompleta>(respuesta);
        Assert.Equal(EstadoCompra.Confirmada, confirmada.Estado);
        Assert.NotNull(confirmada.ConfirmadaEn);
        Assert.Equal((10, 100m), await ExistenciaAsync(producto[40])); // (5 × 80 + 5 × 120) ÷ 10
        var movimientos = await MovimientosAsync(producto[40]);
        Assert.Equal([(TipoMovimiento.Compra, 5, primera.Id), (TipoMovimiento.Compra, 5, segunda.Id)], movimientos);
    }

    [Fact]
    public async Task Confirmada_ya_no_se_confirma_ni_se_corrige_y_sin_tallas_no_se_confirma()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40);
        var confirmada = await ConfirmadaAsync(dueno, (producto[40], 5, 80m));
        var vacia = await BorradorAsync(dueno);

        var otraVez = await dueno.PostAsync($"{Ruta}/{confirmada.Id}/confirmacion", null, CancellationToken);
        var corregir = await FijarAsync(dueno, confirmada.Id, (producto[40], 9, 80m));
        var sinTallas = await dueno.PostAsync($"{Ruta}/{vacia.Id}/confirmacion", null, CancellationToken);

        Assert.Equal("compra.no_es_borrador", (await LeerAsync<Problema>(otraVez)).Codigo);
        Assert.Equal(HttpStatusCode.Conflict, corregir.StatusCode);
        Assert.Equal("compra.sin_tallas", (await LeerAsync<Problema>(sinTallas)).Codigo);
        Assert.Equal((5, 80m), await ExistenciaAsync(producto[40]));
    }

    [Fact]
    public async Task Anular_una_confirmada_exige_el_permiso_y_saca_sus_pares()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40);
        await ConfirmadaAsync(dueno, (producto[40], 5, 80m));
        var compra = await ConfirmadaAsync(dueno, (producto[40], 5, 120m));
        var (bodeguero, _) = await UsuarioConSesionAsync("bodega1", "Bodeguero");

        var sinPermiso = await bodeguero.PostAsync($"{Ruta}/{compra.Id}/anulacion", null, CancellationToken);
        var respuesta = await dueno.PostAsync($"{Ruta}/{compra.Id}/anulacion", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, sinPermiso.StatusCode);
        Assert.Equal("compra.anular_sin_permiso", (await LeerAsync<Problema>(sinPermiso)).Codigo);
        Assert.Equal(EstadoCompra.Anulada, (await LeerAsync<CompraCompleta>(respuesta)).Estado);
        Assert.Equal((5, 80m), await ExistenciaAsync(producto[40])); // vuelve al costo de la primera
        Assert.Equal((TipoMovimiento.Anulacion, -5, compra.Id), (await MovimientosAsync(producto[40]))[^1]);
    }

    [Fact]
    public async Task Si_ya_salieron_pares_no_se_anula_y_dice_que_tallas_faltan()
    {
        var dueno = await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40, 41);
        var compra = await ConfirmadaAsync(dueno, (producto[40], 3, 100m), (producto[41], 2, 100m));
        (await dueno.PostAsJsonAsync(
            $"/api/inventario/variantes/{producto[40]}/ajustes", new SolicitudAjuste(TipoAjuste.Salida, 2, "Par dañado"), Json, CancellationToken))
            .EnsureSuccessStatusCode();

        var respuesta = await dueno.PostAsync($"{Ruta}/{compra.Id}/anulacion", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        var problema = await LeerAsync<Problema>(respuesta);
        Assert.Equal(ErroresCompras.CodigoFaltanPares, problema.Codigo);
        Assert.Contains("Runner X talla 40 (quedan 1, la compra trajo 3)", problema.Detail);
        Assert.DoesNotContain("talla 41", problema.Detail);
        Assert.Equal((1, 100m), await ExistenciaAsync(producto[40]));
        Assert.Equal((2, 100m), await ExistenciaAsync(producto[41]));
    }

    [Fact]
    public async Task Un_borrador_lo_anula_quien_gestiona_compras_sin_tocar_el_inventario()
    {
        await ClienteConSesionAsync();
        var producto = await CrearProductoAsync("Runner X", "RX", 40);
        var (bodeguero, _) = await UsuarioConSesionAsync("bodega1", "Bodeguero");
        var compra = await BorradorAsync(bodeguero);
        await FijarAsync(bodeguero, compra.Id, (producto[40], 3, 100m));

        var respuesta = await bodeguero.PostAsync($"{Ruta}/{compra.Id}/anulacion", null, CancellationToken);
        var otraVez = await bodeguero.PostAsync($"{Ruta}/{compra.Id}/anulacion", null, CancellationToken);

        Assert.Equal(EstadoCompra.Anulada, (await LeerAsync<CompraCompleta>(respuesta)).Estado);
        Assert.Equal("compra.ya_anulada", (await LeerAsync<Problema>(otraVez)).Codigo);
        Assert.Equal((0, 0m), await ExistenciaAsync(producto[40]));
    }

    [Fact]
    public async Task La_lista_oculta_las_anuladas_y_busca_por_numero_proveedor_o_documento()
    {
        var dueno = await ClienteConSesionAsync();
        var central = await CrearProveedorAsync();
        var sol = await CrearProveedorAsync("Calzado El Sol");
        var producto = await CrearProductoAsync("Runner X", "RX", 40);
        await ConfirmadaAsync(dueno, (producto[40], 3, 100m)); // C-000001, Distribuidora Central
        await CrearCompraAsync(dueno, new SolicitudCompra(sol, Hoy(), "FAC-77"));
        await CrearCompraAsync(dueno, new SolicitudCompra(central, Hoy(), null));
        var anulada = await BorradorAsync(dueno);
        (await dueno.PostAsync($"{Ruta}/{anulada.Id}/anulacion", null, CancellationToken)).EnsureSuccessStatusCode(); // C-000004

        Assert.Equal(["C-000003", "C-000002", "C-000001"], Numeros(await ListarAsync(dueno, "")));
        Assert.Equal(["C-000002"], Numeros(await ListarAsync(dueno, "?busqueda=c-000002")));
        Assert.Equal(["C-000002"], Numeros(await ListarAsync(dueno, "?busqueda=fac-7")));
        Assert.Equal(["C-000002"], Numeros(await ListarAsync(dueno, "?busqueda=EL SOL")));
        Assert.Equal(["C-000001"], Numeros(await ListarAsync(dueno, "?estado=confirmada")));
        Assert.Equal(["C-000004"], Numeros(await ListarAsync(dueno, "?estado=anulada")));
        Assert.Empty((await ListarAsync(dueno, "?busqueda=c-000004")).Elementos); // anulada: oculta sin el filtro
        var primera = (await ListarAsync(dueno, "?estado=confirmada")).Elementos[0];
        Assert.Equal((3, 300m, "Distribuidora Central"), (primera.Pares, primera.Total, primera.Proveedor.Nombre));
    }

    [Fact]
    public async Task Sin_permiso_de_compras_no_se_ve_nada_y_lo_que_no_existe_da_404()
    {
        var dueno = await ClienteConSesionAsync();
        var (vendedor, _) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var sinPermiso = await vendedor.GetAsync(Ruta, CancellationToken);
        var inexistente = await dueno.GetAsync($"{Ruta}/999999", CancellationToken);
        var confirmarInexistente = await dueno.PostAsync($"{Ruta}/999999/confirmacion", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, sinPermiso.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, confirmarInexistente.StatusCode);
    }

    private DateOnly Hoy() => HoraGuatemala.Hoy(Reloj.GetUtcNow());

    private static List<string> Numeros(Pagina<CompraResumen> pagina) => pagina.Elementos.Select(c => c.Numero).ToList();

    private static Task<HttpResponseMessage> CrearCompraAsync(HttpClient cliente, SolicitudCompra solicitud) =>
        cliente.PostAsJsonAsync(Ruta, solicitud, Json, CancellationToken);

    private static Task<HttpResponseMessage> FijarAsync(HttpClient cliente, long compraId, params (long Variante, int Cantidad, decimal Costo)[] tallas) =>
        cliente.PutAsJsonAsync(
            $"{Ruta}/{compraId}/tallas",
            new SolicitudTallasCompra(tallas.Select(t => new SolicitudTallaCompra(t.Variante, t.Cantidad, t.Costo)).ToList()),
            Json,
            CancellationToken);

    private async Task<CompraCompleta> BorradorAsync(HttpClient cliente)
    {
        var proveedorId = await ConDbAsync(db => db.Proveedores.Select(p => (long?)p.Id).FirstOrDefaultAsync(CancellationToken))
            ?? await CrearProveedorAsync();
        var respuesta = await CrearCompraAsync(cliente, new SolicitudCompra(proveedorId, Hoy(), null));
        respuesta.EnsureSuccessStatusCode();
        return await LeerAsync<CompraCompleta>(respuesta);
    }

    private async Task<CompraCompleta> ConfirmadaAsync(HttpClient cliente, params (long Variante, int Cantidad, decimal Costo)[] tallas)
    {
        var compra = await BorradorAsync(cliente);
        (await FijarAsync(cliente, compra.Id, tallas)).EnsureSuccessStatusCode();
        var respuesta = await cliente.PostAsync($"{Ruta}/{compra.Id}/confirmacion", null, CancellationToken);
        respuesta.EnsureSuccessStatusCode();
        return await LeerAsync<CompraCompleta>(respuesta);
    }

    private static async Task<Pagina<CompraResumen>> ListarAsync(HttpClient cliente, string consulta) =>
        (await cliente.GetFromJsonAsync<Pagina<CompraResumen>>($"{Ruta}{consulta}", Json, CancellationToken))!;

    private static async Task<Pagina<ProductoParaCompra>> TallasDisponiblesAsync(HttpClient cliente, string consulta) =>
        (await cliente.GetFromJsonAsync<Pagina<ProductoParaCompra>>($"{Ruta}/tallas-disponibles{consulta}", Json, CancellationToken))!;

    private Task<long> CrearProveedorAsync(string nombre = "Distribuidora Central") =>
        ConDbAsync(async db =>
        {
            var proveedor = new Proveedor(new DatosProveedor(nombre, null, null, null, null));
            db.Proveedores.Add(proveedor);
            await db.SaveChangesAsync(CancellationToken);
            return proveedor.Id;
        });

    /// <summary>Producto guardado directo en la base (sin foto real), con precio de venta 100. Devuelve talla → variante.</summary>
    private Task<Dictionary<int, long>> CrearProductoAsync(string nombre, string codigo, params int[] tallas) =>
        ConDbAsync(async db =>
        {
            var porNumero = await db.Tallas.Where(t => tallas.Contains(t.Numero)).ToDictionaryAsync(t => t.Numero, CancellationToken);
            var producto = Producto.Crear(
                new DatosProducto(nombre, codigo, Genero.Unisex, null, 100m, null), new Marca("Nike"), new Categoria("Deportivo"), $"productos/{codigo}").Valor;
            producto.AgregarVariantes(tallas.Select(t => new DatosVariante(
                porNumero[t], $"{codigo}-{t}", null, null, 100m, 1, Medidas.Ninguna)).ToList());
            db.Productos.Add(producto);
            await db.SaveChangesAsync(CancellationToken);
            return producto.Variantes.ToDictionary(v => v.Talla.Numero, v => v.Id);
        });

    private async Task<(int, decimal)> ExistenciaAsync(long varianteId)
    {
        var existencia = await ConDbAsync(db => db.Existencias.AsNoTracking().SingleAsync(e => e.ProductoVarianteId == varianteId, CancellationToken));
        return (existencia.Cantidad, existencia.CostoPromedio);
    }

    private Task<List<(TipoMovimiento, int, long)>> MovimientosAsync(long varianteId) =>
        ConDbAsync(async db => (await db.MovimientosInventario.AsNoTracking()
                .Where(m => m.ProductoVarianteId == varianteId)
                .OrderBy(m => m.Id)
                .Select(m => new { m.Tipo, m.Cantidad, m.CompraId })
                .ToListAsync(CancellationToken))
            .Select(m => (m.Tipo, m.Cantidad, m.CompraId ?? 0))
            .ToList());
}
