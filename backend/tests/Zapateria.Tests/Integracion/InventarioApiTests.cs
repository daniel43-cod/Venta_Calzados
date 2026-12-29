using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Zapateria.Application.Comun;
using Zapateria.Application.Inventario;
using Zapateria.Application.Usuarios.Roles;
using Zapateria.Domain.Catalogo;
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
        var varianteId = await ConDbAsync(db => db.ProductoVariantes
            .Where(v => v.ProductoId == productoId && v.Talla.Numero == talla)
            .Select(v => v.Id)
            .SingleAsync(CancellationToken));
        await ConDbAsync(db => db.Database.ExecuteSqlRawAsync(
            "UPDATE existencias SET cantidad = {0}, costo_promedio = {1} WHERE producto_variante_id = {2}",
            [pares, costo, varianteId], CancellationToken));
        await RegistrarMovimientoAsync(varianteId, TipoMovimiento.Compra, pares, costo, pares, null, DateTime.UtcNow);
        return varianteId;
    }

    private Task RegistrarMovimientoAsync(
        long varianteId, TipoMovimiento tipo, int cantidad, decimal costo, int despues, string? motivo, DateTime fecha) =>
        ConDbAsync(async db =>
        {
            var dueno = await db.Usuarios.Where(u => u.NombreUsuario == UsuarioSuperadmin).Select(u => u.Id).SingleAsync(CancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO movimientos_inventario (producto_variante_id, tipo, cantidad, costo_unitario, existencia_despues, motivo, creado_en, creado_por)
                VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7})
                """,
                [varianteId, tipo.ToString().ToLowerInvariant(), cantidad, costo, despues, motivo!, fecha, dueno],
                CancellationToken);
        });
}
