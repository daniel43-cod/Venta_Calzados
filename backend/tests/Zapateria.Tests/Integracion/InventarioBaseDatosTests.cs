using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Zapateria.Application.Abstracciones;
using Zapateria.Application.Inventario;
using Zapateria.Domain.Catalogo;
using Zapateria.Domain.Common;
using Zapateria.Domain.Compras;
using Zapateria.Domain.Inventario;

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Base del inventario contra PostgreSQL real: existencia por talla, transacción con bloqueo de filas,
/// historial inmutable y restricciones que viven en la base.
/// </summary>
public class InventarioBaseDatosTests(PostgresFixture postgres) : BaseDePrueba(postgres)
{
    private const string SqlStateRestriccion = "23001"; // restrict_violation, la que lanza el trigger
    private const string SqlStateNoNulo = "23502";
    private static readonly TimeSpan EsperaParaQueLaSegundaLlegueAlBloqueo = TimeSpan.FromMilliseconds(300);

    /// <summary>Compra en borrador a la que apuntan los movimientos de compra (la base exige que exista).</summary>
    private long _compraId;

    [Fact]
    public async Task Cada_talla_nueva_nace_con_existencia_en_cero()
    {
        var varianteId = await PrepararTallaAsync();

        var existencia = await LeerExistenciaAsync(varianteId);

        Assert.Equal((0, 0m), (existencia.Cantidad, existencia.CostoPromedio));
    }

    [Fact]
    public async Task Una_compra_guarda_la_existencia_y_su_movimiento_a_nombre_del_usuario()
    {
        var varianteId = await PrepararTallaAsync();
        var usuarioId = await ActuarComoSuperadminAsync();

        var resultado = await ComprarAsync(varianteId, 3, 200m);

        Assert.True(resultado.EsExito);
        var existencia = await LeerExistenciaAsync(varianteId);
        Assert.Equal((3, 200m), (existencia.Cantidad, existencia.CostoPromedio));
        var movimiento = Assert.Single(await LeerMovimientosAsync(varianteId));
        Assert.Equal((TipoMovimiento.Compra, 3, 200m, 3), (movimiento.Tipo, movimiento.Cantidad, movimiento.CostoUnitario, movimiento.ExistenciaDespues));
        Assert.Equal(usuarioId, movimiento.CreadoPor);
    }

    [Fact]
    public async Task Sin_usuario_en_sesion_la_base_rechaza_el_movimiento()
    {
        var varianteId = await PrepararTallaAsync();
        ActuarComo(null);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => ComprarAsync(varianteId, 3, 200m));

        Assert.Equal(SqlStateNoNulo, Assert.IsType<PostgresException>(error.InnerException).SqlState);
        Assert.Equal(0, (await LeerExistenciaAsync(varianteId)).Cantidad);
    }

    [Fact]
    public async Task Si_la_operacion_falla_no_se_guarda_nada()
    {
        var varianteId = await PrepararTallaAsync();
        await ActuarComoSuperadminAsync();
        await ComprarAsync(varianteId, 1, 200m);

        var resultado = await EnTransaccionAsync(async inventario =>
        {
            var bloqueadas = await inventario.BloquearAsync([varianteId], CancellationToken);
            var existencia = bloqueadas.Valor.De(varianteId);
            existencia.EntrarPorCompra(5, 300m, _compraId); // cambio que no debe quedar
            var salida = existencia.Salir(TipoMovimiento.Ajuste, 10, "Pares dañados");
            return salida.EsFalla ? salida.Error : true;
        });

        Assert.Equal(ErroresInventario.CodigoExistenciaInsuficiente, resultado.Error?.Codigo);
        var existencia = await LeerExistenciaAsync(varianteId);
        Assert.Equal((1, 200m), (existencia.Cantidad, existencia.CostoPromedio));
        Assert.Single(await LeerMovimientosAsync(varianteId));
    }

    [Fact]
    public async Task Dos_salidas_a_la_vez_del_ultimo_par_solo_dejan_pasar_una()
    {
        var varianteId = await PrepararTallaAsync();
        await ActuarComoSuperadminAsync();
        await ComprarAsync(varianteId, 1, 200m);
        var primeraBloqueo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var soltarPrimera = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var primera = EnTransaccionAsync(async inventario =>
        {
            var bloqueadas = await inventario.BloquearAsync([varianteId], CancellationToken);
            primeraBloqueo.SetResult();
            await soltarPrimera.Task;
            return SacarUnPar(bloqueadas.Valor.De(varianteId));
        });
        await primeraBloqueo.Task;
        var segunda = EnTransaccionAsync(async inventario =>
        {
            var bloqueadas = await inventario.BloquearAsync([varianteId], CancellationToken); // espera a la primera
            return SacarUnPar(bloqueadas.Valor.De(varianteId));
        });
        await Task.Delay(EsperaParaQueLaSegundaLlegueAlBloqueo, CancellationToken);
        soltarPrimera.SetResult();

        Assert.True((await primera).EsExito);
        Assert.Equal(ErroresInventario.CodigoExistenciaInsuficiente, (await segunda).Error?.Codigo);
        Assert.Equal(0, (await LeerExistenciaAsync(varianteId)).Cantidad);
        Assert.Equal(2, (await LeerMovimientosAsync(varianteId)).Count); // la compra y una sola salida
    }

    [Fact]
    public async Task Pedir_una_talla_que_no_existe_no_bloquea_nada()
    {
        await PrepararTallaAsync();

        var resultado = await EnTransaccionAsync(async inventario =>
        {
            var bloqueadas = await inventario.BloquearAsync([999_999], CancellationToken);
            return bloqueadas.EsFalla ? bloqueadas.Error : true;
        });

        Assert.Equal(ErroresInventario.VarianteNoEncontrada, resultado.Error);
    }

    [Fact]
    public async Task Bloquear_existencias_fuera_de_una_transaccion_es_un_error_de_programacion()
    {
        var varianteId = await PrepararTallaAsync();
        await using var alcance = Servicios.CreateAsyncScope();
        var bloqueo = alcance.ServiceProvider.GetRequiredService<IBloqueoExistencias>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => bloqueo.BloquearAsync([varianteId], CancellationToken));
    }

    [Theory]
    [InlineData("UPDATE movimientos_inventario SET cantidad = 50")]
    [InlineData("DELETE FROM movimientos_inventario")]
    [InlineData("TRUNCATE movimientos_inventario")]
    public async Task El_historial_de_inventario_no_se_edita_ni_se_borra(string sql)
    {
        var varianteId = await PrepararTallaAsync();
        await ActuarComoSuperadminAsync();
        await ComprarAsync(varianteId, 3, 200m);

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(
            () => db.Database.ExecuteSqlRawAsync(sql, CancellationToken)));

        Assert.Equal(SqlStateRestriccion, error.SqlState);
        Assert.Single(await LeerMovimientosAsync(varianteId));
    }

    [Fact]
    public async Task La_base_rechaza_una_existencia_negativa()
    {
        var varianteId = await PrepararTallaAsync();

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE existencias SET cantidad = -1 WHERE producto_variante_id = {0}", [varianteId], CancellationToken)));

        Assert.Equal("ck_existencias_cantidad", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_una_segunda_existencia_para_la_misma_talla()
    {
        var varianteId = await PrepararTallaAsync();

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO existencias (producto_variante_id, cantidad, costo_promedio, creado_en) VALUES ({0}, 0, 0, now())",
            [varianteId], CancellationToken)));

        Assert.Equal("ix_existencias_producto_variante_id", error.ConstraintName);
    }

    [Fact]
    public async Task La_base_rechaza_un_movimiento_de_compra_sin_su_compra()
    {
        var varianteId = await PrepararTallaAsync();
        var usuarioId = await ActuarComoSuperadminAsync();

        var error = await ConDbAsync(db => Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO movimientos_inventario (producto_variante_id, tipo, cantidad, costo_unitario, existencia_despues, creado_en, creado_por)
            VALUES ({0}, 'compra', 3, 100, 3, now(), {1})
            """,
            [varianteId, usuarioId], CancellationToken)));

        Assert.Equal("ck_movimientos_inventario_compra_id", error.ConstraintName);
    }

    private static Resultado<bool> SacarUnPar(Existencia existencia)
    {
        var salida = existencia.Salir(TipoMovimiento.Ajuste, 1, "Par de exhibición dañado");
        return salida.EsFalla ? salida.Error : true;
    }

    private Task<Resultado<bool>> ComprarAsync(long varianteId, int cantidad, decimal costo) =>
        EnTransaccionAsync(async inventario =>
        {
            var bloqueadas = await inventario.BloquearAsync([varianteId], CancellationToken);
            if (bloqueadas.EsFalla)
            {
                return bloqueadas.Error;
            }

            bloqueadas.Valor.De(varianteId).EntrarPorCompra(cantidad, costo, _compraId);
            return true;
        });

    /// <summary>Cada llamada es una petición nueva: su propio alcance, contexto y transacción.</summary>
    private async Task<Resultado<bool>> EnTransaccionAsync(Func<IInventarioEnTransaccion, Task<Resultado<bool>>> operacion)
    {
        await using var alcance = Servicios.CreateAsyncScope();
        var transacciones = alcance.ServiceProvider.GetRequiredService<TransaccionesInventario>();
        return await transacciones.EjecutarAsync(operacion, CancellationToken);
    }

    private async Task<long> ActuarComoSuperadminAsync()
    {
        var id = await ConDbAsync(db => db.Usuarios.Select(u => u.Id).SingleAsync(CancellationToken));
        ActuarComo(id);
        return id;
    }

    private async Task<long> PrepararTallaAsync()
    {
        await InicializarAsync();
        return await ConDbAsync(async db =>
        {
            var talla = await db.Tallas.SingleAsync(t => t.Numero == 40, CancellationToken);
            var datos = new DatosProducto("Runner X", "RX", Genero.Unisex, null, 450m, null);
            var producto = Producto.Crear(datos, new Marca("Nike"), new Categoria("Deportivo"), "productos/a").Valor;
            producto.AgregarVariantes([new DatosVariante(talla, "RX-40", null, null, 450m, 1, Medidas.Ninguna)]);

            db.Productos.Add(producto);
            var compra = Compra.Crear(new DatosCompra(new DateOnly(2026, 1, 5), null), new Proveedor(new DatosProveedor("Distribuidora Central", null, null, null, null)), DateOnly.MaxValue).Valor;
            db.Compras.Add(compra);
            await db.SaveChangesAsync(CancellationToken);
            _compraId = compra.Id;
            return producto.Variantes.Single().Id;
        });
    }

    private Task<Existencia> LeerExistenciaAsync(long varianteId) =>
        ConDbAsync(db => db.Existencias.AsNoTracking().SingleAsync(e => e.ProductoVarianteId == varianteId, CancellationToken));

    private Task<List<MovimientoInventario>> LeerMovimientosAsync(long varianteId) =>
        ConDbAsync(db => db.MovimientosInventario.AsNoTracking()
            .Where(m => m.ProductoVarianteId == varianteId)
            .OrderBy(m => m.Id)
            .ToListAsync(CancellationToken));
}
