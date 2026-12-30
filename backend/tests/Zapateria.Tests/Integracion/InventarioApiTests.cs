using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Comun;
using Zapateria.Application.Inventario;
using Zapateria.Application.Inventario.Revision;
using Zapateria.Application.Usuarios.Roles;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;
using Zapateria.Domain.Seguridad;

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Inventario por la API: existencias por producto con su estado por talla, filtros, historial de una talla y
/// quién ve los costos (solo con <c>inventario.ver_costos</c>).
/// </summary>
public class InventarioApiTests(PostgresFixture postgres, RustfsFixture rustfs) : GestionApiDePrueba(postgres)
{
    /// <summary>Solo para firmar las URL de las miniaturas; ninguna prueba sube fotos.</summary>
    protected override Dictionary<string, string?> ConfiguracionAlmacenamiento() => rustfs.Configuracion($"prueba-{Guid.NewGuid():N}");

    [Fact]
    public async Task Cada_talla_llega_con_sus_pares_su_estado_y_el_costo_para_quien_puede_verlo()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (38, 2, 0), (40, 2, 5), (41, 2, 1));
        await DarParesAsync(id, 40, 5, 210.50m);
        await DarParesAsync(id, 41, 1, 200m);

        var producto = Assert.Single((await ListarAsync(dueno, "")).Elementos);

        Assert.Equal(("Runner X", "Nike", 6), (producto.Nombre, producto.Marca, producto.TotalPares));
        Assert.Equal(
            [(38, 0, EstadoExistencia.Agotado, (decimal?)0m), (40, 5, EstadoExistencia.Disponible, 210.50m), (41, 1, EstadoExistencia.BajoMinimo, 200m)],
            producto.Tallas.Select(t => (t.Talla, t.Cantidad, t.Estado, t.CostoPromedio)));
    }

    [Fact]
    public async Task Sin_el_permiso_de_costos_los_costos_llegan_vacios()
    {
        await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 2, 5));
        var varianteId = await DarParesAsync(id, 40, 5, 210.50m);
        var (vendedor, _) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var producto = Assert.Single((await ListarAsync(vendedor, "")).Elementos);
        var movimiento = Assert.Single((await MovimientosAsync(vendedor, varianteId)).Elementos);

        Assert.Equal(5, producto.Tallas[0].Cantidad);
        Assert.Null(producto.Tallas[0].CostoPromedio);
        Assert.Null(movimiento.CostoUnitario);
    }

    [Fact]
    public async Task Los_filtros_dejan_los_productos_con_alguna_talla_en_ese_estado()
    {
        var dueno = await ClienteConSesionAsync();
        var conPares = await CrearProductoAsync("Alto", "AL", (40, 1, 5));
        var bajo = await CrearProductoAsync("Bajo", "BA", (40, 2, 2));
        await CrearProductoAsync("Cero", "CE", (40, 1, 0));
        await DarParesAsync(conPares, 40, 5, 100m);
        await DarParesAsync(bajo, 40, 2, 100m);

        Assert.Equal(["Bajo"], Nombres(await ListarAsync(dueno, "?estado=bajoMinimo")));
        Assert.Equal(["Cero"], Nombres(await ListarAsync(dueno, "?estado=agotado")));
        Assert.Equal(["Alto", "Bajo", "Cero"], Nombres(await ListarAsync(dueno, "")));
        Assert.Equal(["Bajo"], Nombres(await ListarAsync(dueno, "?busqueda=ba-40")));
    }

    [Fact]
    public async Task Lo_inactivo_solo_aparece_si_aun_le_quedan_pares()
    {
        var dueno = await ClienteConSesionAsync();
        var conPares = await CrearProductoAsync("Con pares", "CP", (40, 1, 0), (41, 1, 0));
        var sinPares = await CrearProductoAsync("Sin pares", "SP", (40, 1, 0));
        await DarParesAsync(conPares, 40, 3, 100m);
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE productos SET activo = false WHERE id IN ({0}, {1})", [conPares, sinPares], CancellationToken));
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE producto_variantes SET activo = false WHERE producto_id = {0}", [conPares], CancellationToken));

        var producto = Assert.Single((await ListarAsync(dueno, "")).Elementos);

        Assert.Equal(("Con pares", false), (producto.Nombre, producto.Activo));
        Assert.Equal([(40, false)], producto.Tallas.Select(t => (t.Talla, t.Activa)));
    }

    [Fact]
    public async Task Las_existencias_de_un_producto_se_piden_por_su_id()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 2, 0));

        var producto = await dueno.GetFromJsonAsync<ExistenciasProducto>($"/api/inventario/productos/{id}", Json, CancellationToken);
        var inexistente = await dueno.GetAsync("/api/inventario/productos/999999", CancellationToken);

        Assert.Equal((id, 0), (producto!.ProductoId, producto.TotalPares));
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    [Fact]
    public async Task El_historial_va_del_mas_reciente_al_mas_antiguo_con_quien_lo_hizo()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 2, 0));
        var varianteId = await DarParesAsync(id, 40, 5, 200m);
        await RegistrarMovimientoAsync(varianteId, TipoMovimiento.Ajuste, -1, 200m, 4, "Par dañado", DateTime.UtcNow.AddMinutes(1));

        var historial = await MovimientosAsync(dueno, varianteId);
        var inexistente = await dueno.GetAsync("/api/inventario/variantes/999999/movimientos", CancellationToken);

        Assert.Equal(
            [(TipoMovimiento.Ajuste, -1, 4, "Par dañado"), (TipoMovimiento.Compra, 5, 5, (string?)null)],
            historial.Elementos.Select(m => (m.Tipo, m.Cantidad, m.ExistenciaDespues, m.Motivo)));
        Assert.All(historial.Elementos, m => Assert.Equal("Dueño Ceniza", m.Usuario));
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    [Fact]
    public async Task Sin_inventario_ver_no_se_ve_el_inventario()
    {
        var dueno = await ClienteConSesionAsync();
        var rol = await dueno.PostAsJsonAsync(
            "/api/roles", new SolicitudRol("Solo catálogo", null, [Permisos.ProductosVer]), Json, CancellationToken);
        rol.EnsureSuccessStatusCode();
        var (cliente, _) = await UsuarioConSesionAsync("catalogo1", "Solo catálogo");

        var respuesta = await cliente.GetAsync("/api/inventario/productos", CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task La_alerta_cuenta_lo_agotado_y_bajo_minimo_y_muestra_primero_lo_mas_urgente()
    {
        var dueno = await ClienteConSesionAsync();
        var runner = await CrearProductoAsync("Runner X", "RX", (38, 2, 0), (39, 0, 0), (40, 2, 5), (41, 3, 2));
        var bota = await CrearProductoAsync("Bota", "BO", (40, 1, 1));
        var inactivo = await CrearProductoAsync("Inactivo", "IN", (40, 2, 0));
        await DarParesAsync(runner, 40, 5, 100m);
        await DarParesAsync(runner, 41, 2, 100m);
        await DarParesAsync(bota, 40, 1, 100m);
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE productos SET activo = false WHERE id = {0}", [inactivo], CancellationToken));

        var alerta = (await dueno.GetFromJsonAsync<ResumenExistenciasBajas>("/api/inventario/existencias-bajas", Json, CancellationToken))!;

        // La 39 (mínimo 0), la 40 con pares de sobra y el producto inactivo no avisan.
        Assert.Equal((1, 2), (alerta.Agotadas, alerta.BajoMinimo));
        Assert.Equal(
            [("RX-38", 0, EstadoExistencia.Agotado), ("BO-40", 1, EstadoExistencia.BajoMinimo), ("RX-41", 2, EstadoExistencia.BajoMinimo)],
            alerta.Tallas.Select(t => (t.Sku, t.Cantidad, t.Estado)));
    }

    [Fact]
    public async Task La_alerta_muestra_solo_las_mas_urgentes_y_exige_inventario_ver()
    {
        var dueno = await ClienteConSesionAsync();
        await CrearProductoAsync("Runner X", "RX", (36, 1, 0), (37, 1, 0), (38, 1, 0), (39, 1, 0), (40, 1, 0), (41, 1, 0));
        await dueno.PostAsJsonAsync("/api/roles", new SolicitudRol("Solo catálogo", null, [Permisos.ProductosVer]), Json, CancellationToken);
        var (sinPermiso, _) = await UsuarioConSesionAsync("catalogo1", "Solo catálogo");

        var alerta = (await dueno.GetFromJsonAsync<ResumenExistenciasBajas>("/api/inventario/existencias-bajas", Json, CancellationToken))!;
        var prohibida = await sinPermiso.GetAsync("/api/inventario/existencias-bajas", CancellationToken);

        Assert.Equal(6, alerta.Agotadas);
        Assert.Equal(AlertaExistencias.TallasEnLaAlerta, alerta.Tallas.Count);
        Assert.Equal(HttpStatusCode.Forbidden, prohibida.StatusCode);
    }

    [Fact]
    public async Task Sin_revisiones_la_ultima_viene_vacia_y_al_revisar_todo_cuadra_a_nombre_de_quien_la_pidio()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 2, 0), (41, 2, 0));
        await DarParesAsync(id, 40, 5, 100m);

        var antes = await UltimaRevisionAsync(dueno);
        var respuesta = await dueno.PostAsync("/api/inventario/revisiones", null, CancellationToken);
        var revision = await LeerAsync<RevisionResumen>(respuesta);
        var despues = await UltimaRevisionAsync(dueno);

        Assert.Null(antes.Ultima);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.Equal((2, false, "Dueño Ceniza"), (revision.TallasRevisadas, revision.Automatica, revision.RealizadaPor));
        Assert.Empty(revision.Diferencias);
        Assert.Equal(revision.Id, despues.Ultima!.Id);
    }

    [Fact]
    public async Task La_revision_senala_las_tallas_cuyos_pares_no_cuadran_con_sus_movimientos()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (39, 2, 0), (40, 2, 0), (41, 2, 0));
        await DarParesAsync(id, 39, 3, 100m);
        var talla40 = await DarParesAsync(id, 40, 5, 100m);
        var talla41 = await VarianteIdAsync(id, 41);
        // Alguien cambió la existencia en la base sin registrar un movimiento.
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE existencias SET cantidad = CASE producto_variante_id WHEN {0} THEN 4 ELSE 2 END WHERE producto_variante_id IN ({0}, {1})",
            [talla40, talla41], CancellationToken));

        var revision = await LeerAsync<RevisionResumen>(await dueno.PostAsync("/api/inventario/revisiones", null, CancellationToken));

        Assert.Equal(3, revision.TallasRevisadas);
        Assert.Equal(
            [("RX-40", 4, 5, (int?)5), ("RX-41", 2, 0, (int?)null)],
            revision.Diferencias.Select(d => (d.Sku, d.Existencia, d.SumaMovimientos, d.UltimaExistenciaDespues)));
        Assert.All(revision.Diferencias, d => Assert.Equal(("Runner X", id), (d.Producto, d.ProductoId)));
    }

    [Fact]
    public async Task La_revision_es_solo_de_administracion()
    {
        await ClienteConSesionAsync();
        var (admin, _) = await UsuarioConSesionAsync("admin1", "Administrador");
        var (vendedor, _) = await UsuarioConSesionAsync("vendedor1", "Vendedor");

        var delAdmin = await admin.PostAsync("/api/inventario/revisiones", null, CancellationToken);
        var delVendedor = await vendedor.GetAsync("/api/inventario/revisiones/ultima", CancellationToken);

        Assert.Equal(HttpStatusCode.Created, delAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delVendedor.StatusCode);
    }

    [Fact]
    public async Task Un_ajuste_de_salida_saca_los_pares_y_queda_en_el_historial_con_su_motivo()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 1, 0));
        var varianteId = await DarParesAsync(id, 40, 3, 200m);

        var respuesta = await AjustarAsync(dueno, varianteId, TipoAjuste.Salida, 1, "  Par dañado  ");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(new AjusteRegistrado(2, -1), await LeerAsync<AjusteRegistrado>(respuesta));
        var ultimo = (await MovimientosAsync(dueno, varianteId)).Elementos[0];
        Assert.Equal((TipoMovimiento.Ajuste, -1, 2, "Par dañado", 200m, "Dueño Ceniza"),
            (ultimo.Tipo, ultimo.Cantidad, ultimo.ExistenciaDespues, ultimo.Motivo, ultimo.CostoUnitario, ultimo.Usuario));
    }

    [Fact]
    public async Task Un_conteo_ajusta_la_diferencia_contra_la_existencia_real()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 1, 0));
        var varianteId = await DarParesAsync(id, 40, 3, 200m);

        var respuesta = await AjustarAsync(dueno, varianteId, TipoAjuste.Conteo, 5, "Conteo físico");
        var igual = await AjustarAsync(dueno, varianteId, TipoAjuste.Conteo, 5, "Conteo físico");

        Assert.Equal(new AjusteRegistrado(5, 2), await LeerAsync<AjusteRegistrado>(respuesta));
        Assert.Equal(HttpStatusCode.Conflict, igual.StatusCode);
        Assert.Equal("inventario.conteo_sin_diferencia", (await LeerAsync<Problema>(igual)).Codigo);
    }

    [Fact]
    public async Task Una_talla_sin_compras_no_recibe_pares_por_ajuste()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 1, 0));
        var varianteId = await VarianteIdAsync(id, 40);

        var respuesta = await AjustarAsync(dueno, varianteId, TipoAjuste.Entrada, 2, "Aparecieron en bodega");

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("inventario.sin_costo", (await LeerAsync<Problema>(respuesta)).Codigo);
        Assert.Empty((await MovimientosAsync(dueno, varianteId)).Elementos);
    }

    [Theory]
    [InlineData(TipoAjuste.Salida, 1, "   ", "Motivo")]
    [InlineData(TipoAjuste.Salida, 0, "Dañado", "Cantidad")]
    [InlineData(TipoAjuste.Conteo, -1, "Conteo", "Cantidad")]
    [InlineData(TipoAjuste.Entrada, 10_000, "Encontrados", "Cantidad")]
    public async Task El_servidor_valida_el_ajuste(TipoAjuste tipo, int cantidad, string motivo, string campo)
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 1, 0));
        var varianteId = await DarParesAsync(id, 40, 3, 200m);

        var respuesta = await AjustarAsync(dueno, varianteId, tipo, cantidad, motivo);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains(campo, (await LeerAsync<Problema>(respuesta)).Errors!.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Sin_inventario_ajustar_no_se_ajusta_y_una_talla_inexistente_da_404()
    {
        var dueno = await ClienteConSesionAsync();
        var id = await CrearProductoAsync("Runner X", "RX", (40, 1, 0));
        var varianteId = await DarParesAsync(id, 40, 3, 200m);
        var (bodeguero, _) = await UsuarioConSesionAsync("bodeguero1", "Bodeguero");

        var sinPermiso = await AjustarAsync(bodeguero, varianteId, TipoAjuste.Salida, 1, "Dañado");
        var inexistente = await AjustarAsync(dueno, 999_999, TipoAjuste.Salida, 1, "Dañado");

        Assert.Equal(HttpStatusCode.Forbidden, sinPermiso.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        Assert.Single((await MovimientosAsync(dueno, varianteId)).Elementos);
    }

    private static Task<HttpResponseMessage> AjustarAsync(HttpClient cliente, long varianteId, TipoAjuste tipo, int cantidad, string motivo) =>
        cliente.PostAsJsonAsync(
            $"/api/inventario/variantes/{varianteId}/ajustes", new SolicitudAjuste(tipo, cantidad, motivo), Json, CancellationToken);

    private Task<long> VarianteIdAsync(long productoId, int talla) =>
        ConDbAsync(db => db.ProductoVariantes
            .Where(v => v.ProductoId == productoId && v.Talla.Numero == talla)
            .Select(v => v.Id)
            .SingleAsync(CancellationToken));

    private static async Task<EstadoRevisionInventario> UltimaRevisionAsync(HttpClient cliente) =>
        (await cliente.GetFromJsonAsync<EstadoRevisionInventario>("/api/inventario/revisiones/ultima", Json, CancellationToken))!;

    private static List<string> Nombres(Pagina<ExistenciasProducto> pagina) => pagina.Elementos.Select(p => p.Nombre).ToList();

    private static async Task<Pagina<ExistenciasProducto>> ListarAsync(HttpClient cliente, string consulta) =>
        (await cliente.GetFromJsonAsync<Pagina<ExistenciasProducto>>($"/api/inventario/productos{consulta}", Json, CancellationToken))!;

    private static async Task<Pagina<MovimientoResumen>> MovimientosAsync(HttpClient cliente, long varianteId) =>
        (await cliente.GetFromJsonAsync<Pagina<MovimientoResumen>>(
            $"/api/inventario/variantes/{varianteId}/movimientos", Json, CancellationToken))!;

    /// <summary>Producto guardado directo en la base (sin foto real): cada talla es (número, mínimo, pares esperados).</summary>
    private Task<long> CrearProductoAsync(string nombre, string codigo, params (int Talla, int Minimo, int Pares)[] tallas) =>
        ConDbAsync(async db =>
        {
            var marca = await db.Marcas.FirstOrDefaultAsync(CancellationToken) ?? new Marca("Nike");
            var categoria = await db.Categorias.FirstOrDefaultAsync(CancellationToken) ?? new Categoria("Deportivo");
            var numeros = tallas.Select(t => t.Talla).ToList();
            var porNumero = await db.Tallas.Where(t => numeros.Contains(t.Numero)).ToDictionaryAsync(t => t.Numero, CancellationToken);

            var producto = Producto.Crear(
                new DatosProducto(nombre, codigo, Genero.Unisex, null, 100m, null), marca, categoria, $"productos/{codigo}").Valor;
            producto.AgregarVariantes(tallas.Select(t => new DatosVariante(
                porNumero[t.Talla], $"{codigo}-{t.Talla}", null, null, 100m, t.Minimo, Medidas.Ninguna)).ToList());
            db.Productos.Add(producto);
            await db.SaveChangesAsync(CancellationToken);
            return producto.Id;
        });

    /// <summary>Simula una compra ya confirmada: existencia y su movimiento a nombre del dueño. Devuelve la talla.</summary>
    private async Task<long> DarParesAsync(long productoId, int talla, int pares, decimal costo)
    {
        var varianteId = await VarianteIdAsync(productoId, talla);
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE existencias SET cantidad = {0}, costo_promedio = {1} WHERE producto_variante_id = {2}",
            [pares, costo, varianteId], CancellationToken));
        var compraId = await CompraDePruebaAsync();
        // Antes que el reloj de la API: lo que registre la prueba después queda como más reciente.
        await RegistrarMovimientoAsync(
            varianteId, TipoMovimiento.Compra, pares, costo, pares, null, Reloj.GetUtcNow().UtcDateTime.AddMinutes(-1), compraId);
        return varianteId;
    }

    /// <summary>Cada movimiento de compra apunta a una compra real (lo exige la base); su estado no importa aquí.</summary>
    private Task<long> CompraDePruebaAsync() =>
        ConDbAsync(async db =>
        {
            var proveedor = await db.Proveedores.FirstOrDefaultAsync(CancellationToken)
                ?? new Proveedor(new DatosProveedor("Distribuidora Central", null, null, null, null));
            var compra = Compra.Crear(new DatosCompra(new DateOnly(2026, 1, 5), null), proveedor, DateOnly.MaxValue).Valor;
            db.Compras.Add(compra);
            await db.SaveChangesAsync(CancellationToken);
            return compra.Id;
        });

    private Task RegistrarMovimientoAsync(
        long varianteId, TipoMovimiento tipo, int cantidad, decimal costo, int despues, string? motivo, DateTime fecha, long? compraId = null) =>
        ConDbAsync(async db =>
        {
            var dueno = await db.Usuarios.Where(u => u.NombreUsuario == UsuarioSuperadmin).Select(u => u.Id).SingleAsync(CancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO movimientos_inventario (producto_variante_id, tipo, cantidad, costo_unitario, existencia_despues, motivo, creado_en, creado_por, compra_id)
                VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8})
                """,
                [varianteId, tipo.ToString().ToLowerInvariant(), cantidad, costo, despues, motivo!, fecha, dueno, compraId!],
                CancellationToken);
        });
}
