using Microsoft.EntityFrameworkCore;
using Npgsql;
using Zapateria.Domain.Catalogo;
using Zapateria.Infrastructure.Persistence;

namespace Zapateria.Tests.Integracion;

/// <summary>Esquema del catálogo: siembra inicial, guardado completo y restricciones que viven en PostgreSQL.</summary>
public class CatalogoBaseDatosTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    private const int Tallas = 30; // 17 a 46

    [Fact]
    public async Task La_primera_instalacion_siembra_tallas_de_17_a_46()
    {
        await InicializarAsync();

        var (tallas, menor, mayor) = await ConDbAsync(async db => (
            await db.Tallas.CountAsync(CancellationToken),
            await db.Tallas.MinAsync(t => t.Numero, CancellationToken),
            await db.Tallas.MaxAsync(t => t.Numero, CancellationToken)));

        Assert.Equal((Tallas, 17, 46), (tallas, menor, mayor));
    }

    [Fact]
    public async Task La_siembra_no_vuelve_a_crear_lo_que_el_dueno_desactivo()
    {
        await InicializarAsync();
        await ConDbAsync(db => db.Tallas.Where(t => t.Numero == 17)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.Activo, false), CancellationToken));

        await InicializarAsync();

        var (tallas, diecisiete) = await ConDbAsync(async db => (
            await db.Tallas.CountAsync(CancellationToken),
            await db.Tallas.SingleAsync(t => t.Numero == 17, CancellationToken)));
        Assert.Equal(Tallas, tallas);
        Assert.False(diecisiete.Activo);
    }

    [Fact]
    public async Task Guarda_y_lee_un_producto_completo_con_variantes_medidas_e_imagenes()
    {
        await InicializarAsync();
        var id = await GuardarProductoAsync("RX", "RX-40", "4006381333931");

        var producto = await ConDbAsync(db => db.Productos.AsNoTracking()
            .Include(p => p.Variantes).ThenInclude(v => v.Talla)
            .Include(p => p.Imagenes)
            .SingleAsync(p => p.Id == id, CancellationToken));

        var variante = Assert.Single(producto.Variantes);
        Assert.Equal("RX-40", variante.Sku);
        Assert.Equal(OrigenCodigoBarras.Fabricante, variante.OrigenCodigoBarras);
        Assert.Equal(26.5m, variante.Medidas.LargoPlantillaCm);
        Assert.Equal("Horma angosta", variante.Medidas.Descripcion);
        Assert.Equal(150m, variante.Precio);
        Assert.Equal(40, variante.Talla.Numero);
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
        await GuardarProductoAsync("RX", "RX-40", null);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => GuardarProductoAsync("RY", "RX-40", null));

        Assert.Equal("ix_producto_variantes_sku", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_la_misma_talla_dos_veces_en_un_producto()
    {
        await InicializarAsync();
        var id = await GuardarProductoAsync("RX", "RX-40", null);

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO producto_variantes (producto_id, talla_id, sku, precio, existencia_minima, activo, creado_en)
            SELECT producto_id, talla_id, 'RX-40-B', precio, existencia_minima, true, now()
            FROM producto_variantes WHERE producto_id = {0}
            """, [id], CancellationToken)));

        Assert.Equal("ix_producto_variantes_producto_id_talla_id", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_deja_que_las_tallas_de_un_producto_compartan_codigo_de_barras()
    {
        await InicializarAsync();
        var productoId = await GuardarProductoAsync("RX", "RX-40", "4006381333931");

        await ConDbAsync(async db =>
        {
            var producto = await db.Productos.Include(p => p.Variantes).ThenInclude(v => v.Talla).SingleAsync(p => p.Id == productoId, CancellationToken);
            var talla41 = await db.Tallas.SingleAsync(t => t.Numero == 41, CancellationToken);
            producto.AgregarVariantes([new DatosVariante(
                talla41, "RX-41", "4006381333931", OrigenCodigoBarras.Fabricante, 150m, 2, Medidas.Ninguna)]);
            await db.SaveChangesAsync(CancellationToken);
        });

        var conCodigo = await ConDbAsync(db => db.ProductoVariantes.CountAsync(v => v.CodigoBarras == "4006381333931", CancellationToken));
        Assert.Equal(2, conCodigo);
    }

    [Fact]
    public async Task La_base_rechaza_un_codigo_de_barras_repetido_en_otro_producto()
    {
        await InicializarAsync();
        await GuardarProductoAsync("RX", "RX-40", "4006381333931");

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => GuardarProductoAsync("RY", "RY-40", "4006381333931"));

        Assert.Equal("ex_producto_variantes_codigo_barras", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }

    [Theory]
    [InlineData("UPDATE producto_variantes SET precio = 0", "ck_producto_variantes_precio")]
    [InlineData("UPDATE producto_variantes SET existencia_minima = -1", "ck_producto_variantes_existencia_minima")]
    [InlineData("UPDATE producto_variantes SET sku = 'rx 40'", "ck_producto_variantes_sku")]
    [InlineData("UPDATE producto_variantes SET codigo_barras = '12AB5678'", "ck_producto_variantes_codigo_barras")]
    [InlineData("UPDATE producto_variantes SET origen_codigo_barras = NULL", "ck_producto_variantes_codigo_con_origen")]
    [InlineData("UPDATE producto_variantes SET largo_plantilla_cm = 0", "ck_producto_variantes_largo_plantilla")]
    [InlineData("UPDATE productos SET codigo = 'r-x'", "ck_productos_codigo")]
    [InlineData("UPDATE productos SET genero = 'otro'", "ck_productos_genero")]
    [InlineData("UPDATE productos SET precio_base = -5", "ck_productos_precio_base")]
    [InlineData("UPDATE productos SET publicado = true", "ck_productos_publicado_en")]
    [InlineData("UPDATE productos SET publicado = true, publicado_en = now(), activo = false", "ck_productos_publicado_activo")]
    [InlineData("UPDATE producto_imagenes SET activo = false", "ck_producto_imagenes_principal_activa")]
    [InlineData("UPDATE tallas SET numero = 0 WHERE numero = 40", "ck_tallas_numero")]
    public async Task La_base_rechaza_datos_invalidos_aunque_el_codigo_fallara(string sql, string restriccion)
    {
        await InicializarAsync();
        await GuardarProductoAsync("RX", "RX-40", "4006381333931");

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(sql, CancellationToken)));

        Assert.Equal(restriccion, error.ConstraintName);
    }

    [Fact]
    public async Task La_base_permite_una_sola_imagen_principal_por_producto()
    {
        await InicializarAsync();
        var id = await GuardarProductoAsync("RX", "RX-40", null);
        await ConDbAsync(async db =>
        {
            var producto = await db.Productos.Include(p => p.Imagenes).SingleAsync(p => p.Id == id, CancellationToken);
            producto.AgregarImagen("productos/segunda");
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
            var talla = await db.Tallas.SingleAsync(t => t.Numero == 40, CancellationToken);

            var datos = new DatosProducto("Runner X", codigo, Genero.Unisex, null, 450m, 1.5m);
            var producto = Producto.Crear(datos, marca, categoria, $"productos/{Guid.NewGuid():N}").Valor;
            var origen = codigoBarras is null ? (OrigenCodigoBarras?)null : OrigenCodigoBarras.Fabricante;
            producto.AgregarVariantes([new DatosVariante(
                talla, sku, codigoBarras, origen, 150m, 2, new Medidas(26.5m, 11m, 9.5m, "Horma angosta"))]);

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
