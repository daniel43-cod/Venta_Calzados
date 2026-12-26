using Microsoft.EntityFrameworkCore;
using Npgsql;
using Zapateria.Domain.Catalogo;
using Zapateria.Infrastructure.Persistence;

namespace Zapateria.Tests.Integracion;

/// <summary>Esquema del catálogo: siembra inicial, guardado completo y restricciones que viven en PostgreSQL.</summary>
public class CatalogoBaseDatosTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    private const int TallasEu = 30; // 17 a 46
    private const int TallasUs = 17; // 5 a 13 con medias
    private const int ColoresIniciales = 11;

    [Fact]
    public async Task La_primera_instalacion_siembra_tallas_eu_y_us_y_colores()
    {
        await InicializarAsync();

        var (eu, us, colores) = await ConDbAsync(async db => (
            await db.Tallas.CountAsync(t => t.Sistema == SistemaTalla.Eu, CancellationToken),
            await db.Tallas.CountAsync(t => t.Sistema == SistemaTalla.Us, CancellationToken),
            await db.Colores.CountAsync(CancellationToken)));

        Assert.Equal(TallasEu, eu);
        Assert.Equal(TallasUs, us);
        Assert.Equal(ColoresIniciales, colores);
    }

    [Fact]
    public async Task La_siembra_no_vuelve_a_crear_lo_que_el_dueno_desactivo()
    {
        await InicializarAsync();
        await ConDbAsync(db => db.Colores.Where(c => c.Abreviatura == "ROS")
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Activo, false), CancellationToken));

        await InicializarAsync();

        var (colores, rosado) = await ConDbAsync(async db => (
            await db.Colores.CountAsync(CancellationToken),
            await db.Colores.SingleAsync(c => c.Abreviatura == "ROS", CancellationToken)));
        Assert.Equal(ColoresIniciales, colores);
        Assert.False(rosado.Activo);
    }

    [Fact]
    public async Task Guarda_y_lee_un_producto_completo_con_variantes_medidas_e_imagenes()
    {
        await InicializarAsync();
        var id = await GuardarProductoAsync("RX", "RX-NEG-40", "4006381333931");

        var producto = await ConDbAsync(db => db.Productos.AsNoTracking()
            .Include(p => p.Variantes).ThenInclude(v => v.Talla)
            .Include(p => p.Imagenes)
            .SingleAsync(p => p.Id == id, CancellationToken));

        var variante = Assert.Single(producto.Variantes);
        Assert.Equal("RX-NEG-40", variante.Sku);
        Assert.Equal(OrigenCodigoBarras.Fabricante, variante.OrigenCodigoBarras);
        Assert.Equal(26.5m, variante.Medidas.LargoPlantillaCm);
        Assert.Equal("Horma angosta", variante.Medidas.Descripcion);
        Assert.Equal(150m, variante.Precio);
        Assert.Equal("40", variante.Talla.Etiqueta);
        Assert.True(Assert.Single(producto.Imagenes).EsPrincipal);
        Assert.Equal(Genero.Unisex, producto.Genero);
    }

    [Fact]
    public async Task La_secuencia_da_codigos_internos_distintos_y_validos()
    {
        await InicializarAsync();

        var codigos = await ConDbAsync(async db =>
        {
            var lista = new List<string>();
            for (var i = 0; i < 3; i++)
            {
                lista.Add(CodigoBarras.GenerarInterno(await SiguienteCorrelativoAsync(db)));
            }

            return lista;
        });

        Assert.Equal(3, codigos.Distinct().Count());
        Assert.All(codigos, c => Assert.True(CodigoBarras.EsEan13Valido(c)));
    }

    [Fact]
    public async Task La_base_rechaza_una_marca_repetida_aunque_cambien_las_mayusculas()
    {
        await InicializarAsync();
        await ConDbAsync(async db =>
        {
            db.Marcas.Add(new Marca("Nike"));
            await db.SaveChangesAsync(CancellationToken);
        });

        var error = await ConDbAsync(async db =>
        {
            db.Marcas.Add(new Marca("NIKE"));
            return await CapturarAsync(db);
        });

        Assert.Equal("ix_marcas_nombre", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_un_sku_repetido_en_otro_producto()
    {
        await InicializarAsync();
        await GuardarProductoAsync("RX", "RX-NEG-40", null);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => GuardarProductoAsync("RY", "RX-NEG-40", null));

        Assert.Equal("ix_producto_variantes_sku", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_un_codigo_de_barras_repetido_en_otro_producto()
    {
        await InicializarAsync();
        await GuardarProductoAsync("RX", "RX-NEG-40", "4006381333931");

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => GuardarProductoAsync("RY", "RY-NEG-40", "4006381333931"));

        Assert.Equal("ix_producto_variantes_codigo_barras", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }

    [Theory]
    [InlineData("UPDATE producto_variantes SET precio = 0", "ck_producto_variantes_precio")]
    [InlineData("UPDATE producto_variantes SET existencia_minima = -1", "ck_producto_variantes_existencia_minima")]
    [InlineData("UPDATE producto_variantes SET sku = 'rx neg'", "ck_producto_variantes_sku")]
    [InlineData("UPDATE producto_variantes SET codigo_barras = '12AB5678'", "ck_producto_variantes_codigo_barras")]
    [InlineData("UPDATE producto_variantes SET origen_codigo_barras = NULL", "ck_producto_variantes_codigo_con_origen")]
    [InlineData("UPDATE producto_variantes SET largo_plantilla_cm = 0", "ck_producto_variantes_largo_plantilla")]
    [InlineData("UPDATE productos SET codigo = 'r-x'", "ck_productos_codigo")]
    [InlineData("UPDATE productos SET genero = 'otro'", "ck_productos_genero")]
    [InlineData("UPDATE productos SET precio_base = -5", "ck_productos_precio_base")]
    [InlineData("UPDATE productos SET publicado = true", "ck_productos_publicado_en")]
    [InlineData("UPDATE productos SET publicado = true, publicado_en = now(), activo = false", "ck_productos_publicado_activo")]
    [InlineData("UPDATE producto_imagenes SET activo = false", "ck_producto_imagenes_principal_activa")]
    [InlineData("UPDATE colores SET hex = '#zzzzzz' WHERE abreviatura = 'NEG'", "ck_colores_hex")]
    [InlineData("UPDATE tallas SET valor = '7,5' WHERE valor = '40'", "ck_tallas_valor")]
    public async Task La_base_rechaza_datos_invalidos_aunque_el_codigo_fallara(string sql, string restriccion)
    {
        await InicializarAsync();
        await GuardarProductoAsync("RX", "RX-NEG-40", "4006381333931");

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(sql, CancellationToken)));

        Assert.Equal(restriccion, error.ConstraintName);
    }

    [Fact]
    public async Task La_base_permite_una_sola_imagen_principal_por_producto()
    {
        await InicializarAsync();
        var id = await GuardarProductoAsync("RX", "RX-NEG-40", null);
        await ConDbAsync(async db =>
        {
            var producto = await db.Productos.Include(p => p.Imagenes).SingleAsync(p => p.Id == id, CancellationToken);
            producto.AgregarImagen("productos/segunda", null);
            await db.SaveChangesAsync(CancellationToken);
        });

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() =>
            db.Database.ExecuteSqlRawAsync("UPDATE producto_imagenes SET es_principal = true", CancellationToken)));

        Assert.Equal("ux_producto_imagenes_una_principal", error.ConstraintName);
    }

    private Task<long> GuardarProductoAsync(string codigo, string sku, string? codigoBarras) =>
        ConDbAsync(async db =>
        {
            var marca = await db.Marcas.FirstOrDefaultAsync(CancellationToken) ?? new Marca("Nike");
            var categoria = await db.Categorias.FirstOrDefaultAsync(CancellationToken) ?? new Categoria("Deportivo");
            var negro = await db.Colores.SingleAsync(c => c.Abreviatura == "NEG", CancellationToken);
            var talla = await db.Tallas.SingleAsync(t => t.Sistema == SistemaTalla.Eu && t.Valor == "40", CancellationToken);

            var datos = new DatosProducto("Runner X", codigo, Genero.Unisex, null, 450m, 1.5m);
            var producto = Producto.Crear(datos, marca, categoria, $"productos/{Guid.NewGuid():N}", negro.Id).Valor;
            var origen = codigoBarras is null ? (OrigenCodigoBarras?)null : OrigenCodigoBarras.Fabricante;
            producto.AgregarVariantes([new DatosVariante(
                negro, talla, sku, codigoBarras, origen, 150m, 2, new Medidas(26.5m, 11m, 9.5m, "Horma angosta"))]);

            db.Productos.Add(producto);
            await db.SaveChangesAsync(CancellationToken);
            return producto.Id;
        });

    private static async Task<long> SiguienteCorrelativoAsync(ZapateriaDbContext db) =>
        await db.Database
            .SqlQueryRaw<long>($"SELECT nextval('{ZapateriaDbContext.NombreSecuenciaCodigosBarras}') AS \"Value\"")
            .SingleAsync(CancellationToken);

    private static async Task<PostgresException> CapturarAsync(DbContext db)
    {
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(CancellationToken));
        return Assert.IsType<PostgresException>(error.InnerException);
    }
}
