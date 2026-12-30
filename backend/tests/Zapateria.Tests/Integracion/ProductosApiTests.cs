using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Amazon.S3;
using Zapateria.Application.Catalogo.Basicos;
using Zapateria.Application.Catalogo.Productos;
using Zapateria.Application.Comun;
using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Integracion;

/// <summary>
/// Productos, variantes y fotos por la API, con PostgreSQL y RustFS reales: creación completa de una vez
/// (datos, tallas y foto), variantes por lote con SKU propuesto, precio por rango de tallas, publicación, código de barras generado y búsqueda.
/// </summary>
public class ProductosApiTests(PostgresFixture postgres, RustfsFixture rustfs) : GestionApiDePrueba(postgres)
{
    private const decimal PrecioBase = 100m;

    private readonly string _bucket = $"prueba-{Guid.NewGuid():N}";
    private HttpClient? _dueno;
    private (long Marca, long Categoria)? _referencias;

    protected override Dictionary<string, string?> ConfiguracionAlmacenamiento() => rustfs.Configuracion(_bucket);

    [Fact]
    public async Task Se_crea_el_producto_completo_de_una_vez_sin_publicar()
    {
        var dueno = await DuenoAsync();
        var tallas = await TallaIdsAsync(dueno, 40, 38);

        var respuesta = await CrearProductoAsync(
            dueno, "rx", ImagenesDePrueba.Png(800, 600), tallas: [new TallaInicial(tallas[0], 3), new TallaInicial(tallas[1], 1)]);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var producto = await LeerAsync<ProductoDetalle>(respuesta);
        Assert.Equal($"/api/productos/{producto.Id}", respuesta.Headers.Location?.OriginalString);
        Assert.Equal(("RX", false, true), (producto.Codigo, producto.Publicado, producto.Activo));
        Assert.Equal(
            [(38, "RX-38", 1, PrecioBase, true), (40, "RX-40", 3, PrecioBase, true)],
            producto.Variantes.Select(v => (v.Talla.Numero, v.Sku, v.ExistenciaMinima, v.Precio, v.Activo)));
        var imagen = Assert.Single(producto.Imagenes);
        Assert.True(imagen.EsPrincipal);

        using var http = new HttpClient();
        var foto = await http.GetAsync(imagen.GrandeUrl, CancellationToken);
        Assert.Equal(HttpStatusCode.OK, foto.StatusCode);
        Assert.Equal("image/webp", foto.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Cada_talla_nace_con_su_codigo_de_barras_el_de_fabrica_o_uno_interno()
    {
        var dueno = await DuenoAsync();
        var tallas = await TallaIdsAsync(dueno, 37, 38, 39);
        const string deFabrica = "7501234567893";

        var respuesta = await CrearProductoAsync(
            dueno, "UR", ImagenesDePrueba.Png(100, 100),
            tallas: [new TallaInicial(tallas[0], 1), new TallaInicial(tallas[1], 1, $" {deFabrica} "), new TallaInicial(tallas[2], 1)]);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var variantes = (await LeerAsync<ProductoDetalle>(respuesta)).Variantes.OrderBy(v => v.Talla.Numero).ToList();
        Assert.Equal((deFabrica, OrigenCodigoBarras.Fabricante), (variantes[1].CodigoBarras, variantes[1].OrigenCodigoBarras));
        foreach (var generada in new[] { variantes[0], variantes[2] })
        {
            Assert.Equal(OrigenCodigoBarras.Generado, generada.OrigenCodigoBarras);
            Assert.StartsWith("2", generada.CodigoBarras);
            Assert.True(CodigoBarras.EsEan13Valido(generada.CodigoBarras!));
        }

        Assert.NotEqual(variantes[0].CodigoBarras, variantes[2].CodigoBarras);
    }

    [Fact]
    public async Task El_boton_generar_da_codigos_internos_distintos_que_se_guardan_como_generados()
    {
        var dueno = await DuenoAsync();
        var talla40 = (await TallaIdsAsync(dueno, 40))[0];

        var primero = await LeerAsync<CodigoBarrasGenerado>(await dueno.PostAsync("/api/productos/codigos-barras-generados", null, CancellationToken));
        var segundo = await LeerAsync<CodigoBarrasGenerado>(await dueno.PostAsync("/api/productos/codigos-barras-generados", null, CancellationToken));
        var creado = await CrearProductoAsync(
            dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(talla40, 1, primero.Codigo, OrigenCodigoBarras.Generado)]);

        Assert.True(CodigoBarras.EsInterno(primero.Codigo));
        Assert.NotEqual(primero.Codigo, segundo.Codigo);
        var variante = (await LeerAsync<ProductoDetalle>(creado)).Variantes.Single();
        Assert.Equal((primero.Codigo, OrigenCodigoBarras.Generado), (variante.CodigoBarras, variante.OrigenCodigoBarras));
    }

    [Fact]
    public async Task Solo_quien_crea_productos_pide_un_codigo_generado()
    {
        var (vendedor, _) = await UsuarioConSesionAsync("vendedora", "Vendedor");

        var respuesta = await vendedor.PostAsync("/api/productos/codigos-barras-generados", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_codigo_de_fabrica_que_ya_usa_otra_talla_no_crea_el_producto_ni_sube_la_foto()
    {
        var dueno = await DuenoAsync();
        var (otro, variante) = await ProductoConVarianteAsync(dueno, "AA");
        var talla41 = (await TallaIdsAsync(dueno, 41))[0];
        var archivosAntes = await ArchivosEnAlmacenAsync();

        var respuesta = await CrearProductoAsync(
            dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(talla41, 1, variante.CodigoBarras)]);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("variante.codigo_barras_repetido", (await LeerAsync<Problema>(respuesta)).Codigo);
        Assert.Equal(otro.Codigo, (await ListarAsync(dueno, "")).Single().Codigo);
        Assert.Equal(archivosAntes, await ArchivosEnAlmacenAsync());
    }

    [Fact]
    public async Task Un_codigo_de_fabrica_mal_escrito_responde_400()
    {
        var dueno = await DuenoAsync();
        var tallas = await TallaIdsAsync(dueno, 40);

        var malEscrito = await CrearProductoAsync(
            dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(tallas[0], 1, "7501234567890")]);

        Assert.Contains("tallas[0].codigoBarras", (await LeerAsync<Problema>(malEscrito)).Errors!.Keys);
        Assert.Empty(await ListarAsync(dueno, ""));
    }

    [Fact]
    public async Task Sin_tallas_con_tallas_repetidas_o_un_minimo_negativo_responde_400_y_no_crea_nada()
    {
        var dueno = await DuenoAsync();
        var talla40 = (await TallaIdsAsync(dueno, 40))[0];

        var sinTallas = await CrearProductoAsync(dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: []);
        var repetidas = await CrearProductoAsync(
            dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(talla40, 1), new TallaInicial(talla40, 2)]);
        var minimoNegativo = await CrearProductoAsync(dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(talla40, -1)]);

        Assert.Contains("tallas", (await LeerAsync<Problema>(sinTallas)).Errors!.Keys);
        Assert.Contains("tallas", (await LeerAsync<Problema>(repetidas)).Errors!.Keys);
        Assert.Contains("tallas[0].existenciaMinima", (await LeerAsync<Problema>(minimoNegativo)).Errors!.Keys);
        Assert.Empty(await ListarAsync(dueno, ""));
        Assert.Equal(0, await ArchivosEnAlmacenAsync());
    }

    [Fact]
    public async Task Una_talla_que_no_existe_no_crea_el_producto_ni_sube_la_foto()
    {
        var dueno = await DuenoAsync();

        var respuesta = await CrearProductoAsync(dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(999_999, 1)]);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("variante.talla_inexistente", (await LeerAsync<Problema>(respuesta)).Codigo);
        Assert.Empty(await ListarAsync(dueno, ""));
        Assert.Equal(0, await ArchivosEnAlmacenAsync());
    }

    [Fact]
    public async Task Si_falla_despues_de_subir_la_foto_no_queda_ni_el_producto_ni_la_foto()
    {
        var dueno = await DuenoAsync();
        var talla41 = (await TallaIdsAsync(dueno, 41))[0];
        (await dueno.PutAsJsonAsync($"/api/tallas/{talla41}/estado", new SolicitudEstado(false), Json, CancellationToken)).EnsureSuccessStatusCode();

        var respuesta = await CrearProductoAsync(dueno, "RX", ImagenesDePrueba.Png(100, 100), tallas: [new TallaInicial(talla41, 1)]);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("variante.talla_inactiva", (await LeerAsync<Problema>(respuesta)).Codigo);
        Assert.Empty(await ListarAsync(dueno, ""));
        Assert.Equal(0, await ArchivosEnAlmacenAsync());
    }

    [Fact]
    public async Task No_se_crea_si_otro_producto_ya_usa_el_sku_propuesto()
    {
        var dueno = await DuenoAsync();
        var (otro, variante) = await ProductoConVarianteAsync(dueno, "AA");
        (await ActualizarVarianteAsync(dueno, otro.Id, variante.Id, "RX-40", null)).EnsureSuccessStatusCode();

        var respuesta = await CrearProductoAsync(dueno, "RX", ImagenesDePrueba.Png(100, 100));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("variante.sku_repetido", (await LeerAsync<Problema>(respuesta)).Codigo);
        Assert.Equal("AA", (await ListarAsync(dueno, "")).Single().Codigo);
    }

    [Fact]
    public async Task Sin_foto_o_con_un_archivo_que_no_es_imagen_responde_400()
    {
        var dueno = await DuenoAsync();

        var sinFoto = await CrearProductoAsync(dueno, "SF", imagen: null);
        var texto = await CrearProductoAsync(dueno, "TX", "no soy una foto"u8.ToArray());

        Assert.Equal(HttpStatusCode.BadRequest, sinFoto.StatusCode);
        Assert.Equal("imagen.vacia", (await LeerAsync<Problema>(sinFoto)).Codigo);
        Assert.Equal(HttpStatusCode.BadRequest, texto.StatusCode);
        Assert.Equal("imagen.formato_no_permitido", (await LeerAsync<Problema>(texto)).Codigo);
    }

    [Fact]
    public async Task Los_datos_del_producto_se_validan_en_el_servidor()
    {
        var dueno = await DuenoAsync();

        var respuesta = await CrearProductoAsync(dueno, "R X", ImagenesDePrueba.Png(100, 100), precioBase: "0");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var errores = (await LeerAsync<Problema>(respuesta)).Errors!;
        Assert.Contains("codigo", errores.Keys);
        Assert.Contains("precioBase", errores.Keys);
    }

    [Fact]
    public async Task Los_campos_que_faltan_responden_con_el_mensaje_en_espanol_de_cada_campo()
    {
        var dueno = await DuenoAsync();

        // Un campo vacío del formulario llega como null: antes respondía ASP.NET en inglés ("The Nombre field is required.").
        var respuesta = await CrearProductoAsync(dueno, "RX", ImagenesDePrueba.Png(100, 100), nombre: "", tallas: []);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var errores = (await LeerAsync<Problema>(respuesta)).Errors!;
        Assert.Equal(["Escribe el nombre."], errores["nombre"]);
        Assert.Equal(["Elige al menos una talla."], errores["tallas"]);
    }

    [Fact]
    public async Task El_codigo_del_producto_es_unico()
    {
        var dueno = await DuenoAsync();
        await ProductoAsync(dueno, "RX");

        var repetido = await CrearProductoAsync(dueno, "rx", ImagenesDePrueba.Png(100, 100));

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Equal("producto.codigo_repetido", (await LeerAsync<Problema>(repetido)).Codigo);
    }

    [Fact]
    public async Task Quien_solo_ve_productos_los_lista_pero_no_los_crea()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "RX");
        var (vendedor, _) = await UsuarioConSesionAsync("vendedora", "Vendedor");

        var lista = await vendedor.GetFromJsonAsync<Pagina<ProductoResumen>>("/api/productos", Json, CancellationToken);
        var detalle = await vendedor.GetAsync($"/api/productos/{producto.Id}", CancellationToken);
        var creacion = await CrearProductoAsync(vendedor, "VD", ImagenesDePrueba.Png(100, 100));
        var publicacion = await vendedor.PutAsJsonAsync(
            $"/api/productos/{producto.Id}/publicacion", new SolicitudPublicacion(true), Json, CancellationToken);

        Assert.Single(lista!.Elementos);
        Assert.Equal(HttpStatusCode.OK, detalle.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, creacion.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, publicacion.StatusCode);
    }

    [Fact]
    public async Task Las_variantes_se_crean_por_lote_con_sku_propuesto_y_precio_base()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "RX", tallas: 38);
        var tallas = await TallaIdsAsync(dueno, 39, 40, 41);

        var respuesta = await AgregarVariantesAsync(dueno, producto.Id, tallas);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var variantes = (await LeerAsync<ProductoDetalle>(respuesta)).Variantes;
        Assert.Equal([38, 39, 40, 41], variantes.Select(v => v.Talla.Numero));
        Assert.Contains(variantes, v => v.Sku == "RX-40");
        Assert.Contains(variantes, v => v.Sku == "RX-41" && v.Talla.Numero == 41);
        Assert.All(variantes, v => Assert.Equal(PrecioBase, v.Precio));
        Assert.All(variantes, v => Assert.Equal(OrigenCodigoBarras.Generado, v.OrigenCodigoBarras));
        Assert.Equal(4, variantes.Select(v => v.CodigoBarras).Distinct().Count());
    }

    [Fact]
    public async Task Una_variante_repetida_no_agrega_ninguna_del_lote()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "RX");
        var tallas = await TallaIdsAsync(dueno, 39, 40);

        var repetida = await AgregarVariantesAsync(dueno, producto.Id, tallas);

        Assert.Equal(HttpStatusCode.Conflict, repetida.StatusCode);
        Assert.Equal("variante.repetida", (await LeerAsync<Problema>(repetida)).Codigo);
        Assert.Single((await DetalleAsync(dueno, producto.Id)).Variantes);
    }

    [Fact]
    public async Task Un_rango_de_tallas_recibe_el_mismo_precio()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "NK", tallas: [.. Enumerable.Range(32, 11)]);
        var grandes = producto.Variantes.Where(v => v.Talla.Numero >= 37).Select(v => v.Id).ToList();

        var respuesta = await dueno.PutAsJsonAsync(
            $"/api/productos/{producto.Id}/variantes/precio", new SolicitudPrecioVariantes(grandes, 150m), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var precios = (await LeerAsync<ProductoDetalle>(respuesta)).Variantes.ToDictionary(v => v.Talla.Numero, v => v.Precio);
        Assert.Equal(100m, precios[36]);
        Assert.Equal(150m, precios[37]);
        var resumen = (await ListarAsync(dueno, "?busqueda=nk")).Single();
        Assert.Equal((100m, 150m, 11), (resumen.PrecioMinimo, resumen.PrecioMaximo, resumen.VariantesActivas));
    }

    [Fact]
    public async Task Solo_se_publica_con_una_variante_activa_y_desactivar_lo_despublica()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "RX");
        var variante = $"/api/productos/{producto.Id}/variantes/{producto.Variantes.Single().Id}/estado";
        await dueno.PutAsJsonAsync(variante, new SolicitudEstado(false), Json, CancellationToken);

        var sinVariantes = await PublicarAsync(dueno, producto.Id);
        await dueno.PutAsJsonAsync(variante, new SolicitudEstado(true), Json, CancellationToken);
        var publicado = await PublicarAsync(dueno, producto.Id);
        var desactivado = await dueno.PutAsJsonAsync($"/api/productos/{producto.Id}/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal("producto.publicar_sin_variantes", (await LeerAsync<Problema>(sinVariantes)).Codigo);
        var detallePublicado = await LeerAsync<ProductoDetalle>(publicado);
        Assert.True(detallePublicado.Publicado);
        Assert.NotNull(detallePublicado.PublicadoEn);
        var detalleDesactivado = await LeerAsync<ProductoDetalle>(desactivado);
        Assert.Equal((false, false), (detalleDesactivado.Activo, detalleDesactivado.Publicado));
    }

    [Fact]
    public async Task La_unica_variante_activa_de_un_publicado_no_se_desactiva()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "RX");
        await PublicarAsync(dueno, producto.Id);

        var respuesta = await dueno.PutAsJsonAsync(
            $"/api/productos/{producto.Id}/variantes/{producto.Variantes[0].Id}/estado", new SolicitudEstado(false), Json, CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal("variante.ultima_de_publicado", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    [Fact]
    public async Task Se_genera_un_ean13_interno_que_no_reemplaza_uno_existente()
    {
        var dueno = await DuenoAsync();
        var (producto, variante) = await ProductoConVarianteAsync(dueno, "RX");
        var ruta = $"/api/productos/{producto.Id}/variantes/{variante.Id}/codigo-barras-generado";
        // Nace con código; se le quita (como si se hubiera borrado uno mal escaneado) para generar otro.
        (await ActualizarVarianteAsync(dueno, producto.Id, variante.Id, variante.Sku, null)).EnsureSuccessStatusCode();

        var generado = await dueno.PostAsync(ruta, null, CancellationToken);
        var otraVez = await dueno.PostAsync(ruta, null, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, generado.StatusCode);
        var conCodigo = (await LeerAsync<ProductoDetalle>(generado)).Variantes.Single();
        Assert.StartsWith("2", conCodigo.CodigoBarras);
        Assert.True(CodigoBarras.EsEan13Valido(conCodigo.CodigoBarras!));
        Assert.Equal(OrigenCodigoBarras.Generado, conCodigo.OrigenCodigoBarras);
        Assert.Equal("variante.ya_tiene_codigo_barras", (await LeerAsync<Problema>(otraVez)).Codigo);
    }

    [Fact]
    public async Task Las_tallas_de_un_producto_pueden_compartir_el_codigo_de_su_caja()
    {
        var dueno = await DuenoAsync();
        var tallas = await TallaIdsAsync(dueno, 40, 41, 42);

        var respuesta = await CrearProductoAsync(
            dueno,
            "RX",
            ImagenesDePrueba.Png(100, 100),
            tallas: [new TallaInicial(tallas[0], 1, "4006381333931"), new TallaInicial(tallas[1], 1, "4006381333931"), new TallaInicial(tallas[2], 1)]);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var producto = await LeerAsync<ProductoDetalle>(respuesta);
        var talla42 = producto.Variantes.Single(v => v.Talla.Numero == 42);
        var compartir = await ActualizarVarianteAsync(dueno, producto.Id, talla42.Id, talla42.Sku, "4006381333931");
        Assert.Equal(HttpStatusCode.OK, compartir.StatusCode);
        Assert.All((await LeerAsync<ProductoDetalle>(compartir)).Variantes, v => Assert.Equal("4006381333931", v.CodigoBarras));
    }

    [Fact]
    public async Task Un_mismo_codigo_generado_se_puede_poner_en_todas_las_tallas()
    {
        var dueno = await DuenoAsync();
        var tallas = await TallaIdsAsync(dueno, 40, 41, 42);
        var generado = await LeerAsync<CodigoBarrasGenerado>(await dueno.PostAsync("/api/productos/codigos-barras-generados", null, CancellationToken));

        var respuesta = await CrearProductoAsync(
            dueno, "RX", ImagenesDePrueba.Png(100, 100),
            tallas: [.. tallas.Select(id => new TallaInicial(id, 1, generado.Codigo, OrigenCodigoBarras.Generado))]);

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        Assert.All(
            (await LeerAsync<ProductoDetalle>(respuesta)).Variantes,
            v => Assert.Equal((generado.Codigo, (OrigenCodigoBarras?)OrigenCodigoBarras.Generado), (v.CodigoBarras, v.OrigenCodigoBarras)));
    }

    [Fact]
    public async Task Las_tallas_que_se_agregan_pueden_llevar_el_codigo_de_las_otras_pero_no_el_de_otro_producto()
    {
        var dueno = await DuenoAsync();
        var (producto, talla40) = await ProductoConVarianteAsync(dueno, "RX");
        var (_, deOtro) = await ProductoConVarianteAsync(dueno, "BB");
        var nuevas = await TallaIdsAsync(dueno, 41, 42);

        var ajeno = await dueno.PostAsJsonAsync(
            $"/api/productos/{producto.Id}/variantes", new SolicitudAgregarVariantes(nuevas, null, 1, deOtro.CodigoBarras), Json, CancellationToken);
        var compartido = await dueno.PostAsJsonAsync(
            $"/api/productos/{producto.Id}/variantes",
            new SolicitudAgregarVariantes(nuevas, null, 1, talla40.CodigoBarras, OrigenCodigoBarras.Generado),
            Json,
            CancellationToken);

        Assert.Equal("variante.codigo_barras_repetido", (await LeerAsync<Problema>(ajeno)).Codigo);
        Assert.Equal(HttpStatusCode.OK, compartido.StatusCode);
        Assert.All((await LeerAsync<ProductoDetalle>(compartido)).Variantes, v => Assert.Equal(talla40.CodigoBarras, v.CodigoBarras));
    }

    [Fact]
    public async Task El_sku_es_unico_en_todo_el_catalogo_y_el_codigo_de_barras_no_se_repite_en_otro_producto()
    {
        var dueno = await DuenoAsync();
        var (primero, varianteA) = await ProductoConVarianteAsync(dueno, "AA");
        var (segundo, varianteB) = await ProductoConVarianteAsync(dueno, "BB");
        (await ActualizarVarianteAsync(dueno, primero.Id, varianteA.Id, varianteA.Sku, "7501234567893")).EnsureSuccessStatusCode();

        var codigoRepetido = await ActualizarVarianteAsync(dueno, segundo.Id, varianteB.Id, varianteB.Sku, "7501234567893");
        var skuRepetido = await ActualizarVarianteAsync(dueno, segundo.Id, varianteB.Id, varianteA.Sku, null);

        Assert.Equal(HttpStatusCode.Conflict, codigoRepetido.StatusCode);
        Assert.Equal("variante.codigo_barras_repetido", (await LeerAsync<Problema>(codigoRepetido)).Codigo);
        Assert.Equal("variante.sku_repetido", (await LeerAsync<Problema>(skuRepetido)).Codigo);
    }

    [Fact]
    public async Task Un_ean13_mal_escrito_responde_400()
    {
        var dueno = await DuenoAsync();
        var (producto, variante) = await ProductoConVarianteAsync(dueno, "RX");

        var respuesta = await ActualizarVarianteAsync(dueno, producto.Id, variante.Id, variante.Sku, "7501234567890");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Contains("codigoBarras", (await LeerAsync<Problema>(respuesta)).Errors!.Keys);
    }

    [Fact]
    public async Task Se_edita_una_variante_con_sus_medidas()
    {
        var dueno = await DuenoAsync();
        var (producto, variante) = await ProductoConVarianteAsync(dueno, "RX");
        var solicitud = new SolicitudVariante("rx-40b", "12345678", OrigenCodigoBarras.Manual, 175.50m, 2, 26.5m, null, null, "Horma ancha");

        var respuesta = await dueno.PutAsJsonAsync($"/api/productos/{producto.Id}/variantes/{variante.Id}", solicitud, Json, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var editada = (await LeerAsync<ProductoDetalle>(respuesta)).Variantes.Single();
        Assert.Equal(("RX-40B", "12345678", 175.50m, 2), (editada.Sku, editada.CodigoBarras, editada.Precio, editada.ExistenciaMinima));
        Assert.Equal(new MedidasVariante(26.5m, null, null, "Horma ancha"), editada.Medidas);
    }

    [Fact]
    public async Task La_busqueda_encuentra_por_nombre_sku_y_codigo_de_barras()
    {
        var dueno = await DuenoAsync();
        var (_, variante) = await ProductoConVarianteAsync(dueno, "RX", nombre: "Runner Xtreme");
        await ProductoAsync(dueno, "OT", nombre: "Sandalia Playa");
        var codigo = variante.CodigoBarras!;

        Assert.Equal("RX", (await ListarAsync(dueno, "?busqueda=xtreme")).Single().Codigo);
        Assert.Equal("RX", (await ListarAsync(dueno, "?busqueda=rx-40")).Single().Codigo);
        Assert.Equal("RX", (await ListarAsync(dueno, $"?busqueda={codigo}")).Single().Codigo);
        Assert.Empty(await ListarAsync(dueno, $"?busqueda={codigo[..6]}"));
        Assert.Equal(2, (await ListarAsync(dueno, "")).Count);
        var resumen = (await ListarAsync(dueno, "?busqueda=runner")).Single();
        Assert.NotNull(resumen.MiniaturaUrl);
    }

    [Fact]
    public async Task Las_fotos_se_agregan_cambian_de_principal_y_se_quitan_salvo_la_ultima()
    {
        var dueno = await DuenoAsync();
        var producto = await ProductoAsync(dueno, "RX");
        var primera = producto.Imagenes.Single();

        var conDos = await LeerAsync<ProductoDetalle>(await AgregarImagenAsync(dueno, producto.Id));
        var segunda = conDos.Imagenes.Single(i => i.Id != primera.Id);
        var principal = await dueno.PutAsync($"/api/productos/{producto.Id}/imagenes/{segunda.Id}/principal", null, CancellationToken);
        var quitada = await dueno.DeleteAsync($"/api/productos/{producto.Id}/imagenes/{segunda.Id}", CancellationToken);
        var ultima = await dueno.DeleteAsync($"/api/productos/{producto.Id}/imagenes/{primera.Id}", CancellationToken);

        Assert.True((await LeerAsync<ProductoDetalle>(principal)).Imagenes.Single(i => i.Id == segunda.Id).EsPrincipal);
        var restante = Assert.Single((await LeerAsync<ProductoDetalle>(quitada)).Imagenes);
        Assert.Equal((primera.Id, true), (restante.Id, restante.EsPrincipal));
        Assert.Equal(HttpStatusCode.Conflict, ultima.StatusCode);
        Assert.Equal("imagen.ultima", (await LeerAsync<Problema>(ultima)).Codigo);
    }

    [Fact]
    public async Task Propone_el_primer_codigo_libre_con_las_iniciales_del_nombre()
    {
        var dueno = await DuenoAsync();

        var libre = await CodigoPropuestoAsync(dueno, "Runner Xtreme");
        await ProductoAsync(dueno, "RX");
        await ProductoAsync(dueno, "RX2");
        var ocupado = await CodigoPropuestoAsync(dueno, "Runner Xtreme");
        var sinLetras = await CodigoPropuestoAsync(dueno, "¡¿ - !?");

        Assert.Equal("RX", libre);
        Assert.Equal("RX3", ocupado);
        Assert.Null(sinLetras);
    }

    [Fact]
    public async Task Solo_quien_crea_productos_pide_el_codigo_propuesto()
    {
        var (vendedor, _) = await UsuarioConSesionAsync("vendedora", "Vendedor");

        var respuesta = await vendedor.GetAsync("/api/productos/codigo-propuesto?nombre=Runner", CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task La_lista_se_filtra_por_genero()
    {
        var dueno = await DuenoAsync();
        (await CrearProductoAsync(dueno, "HO", ImagenesDePrueba.Png(100, 100))).EnsureSuccessStatusCode();
        (await CrearProductoAsync(dueno, "MU", ImagenesDePrueba.Png(100, 100), genero: "mujer")).EnsureSuccessStatusCode();

        var mujer = await ListarAsync(dueno, "?genero=mujer");

        Assert.Equal(("MU", Genero.Mujer), (mujer.Single().Codigo, mujer.Single().Genero));
        Assert.Equal(2, (await ListarAsync(dueno, "")).Count);
    }

    [Fact]
    public async Task Un_valor_que_no_se_puede_convertir_responde_en_espanol_en_su_campo()
    {
        var dueno = await DuenoAsync();

        // Antes respondía ASP.NET en inglés y con el campo en PascalCase ("Genero": "The value '7' is not valid…").
        var genero = await dueno.GetAsync("/api/productos?genero=7", CancellationToken);
        var marca = await dueno.GetAsync("/api/productos?marcaId=abc", CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, genero.StatusCode);
        Assert.Equal(["El valor «7» no es válido."], (await LeerAsync<Problema>(genero)).Errors!["genero"]);
        Assert.Equal(["El valor «abc» no es válido."], (await LeerAsync<Problema>(marca)).Errors!["marcaId"]);
    }

    [Fact]
    public async Task Un_producto_que_no_existe_responde_404()
    {
        var dueno = await DuenoAsync();

        var respuesta = await dueno.GetAsync("/api/productos/999999", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Equal("producto.no_encontrado", (await LeerAsync<Problema>(respuesta)).Codigo);
    }

    /// <summary>Crea por la API como lo hará el front (multipart). Sin tallas indicadas, nace con la 40 y mínimo 1.</summary>
    private async Task<HttpResponseMessage> CrearProductoAsync(
        HttpClient cliente,
        string codigo,
        byte[]? imagen,
        string nombre = "Runner",
        string precioBase = "100.00",
        IReadOnlyList<TallaInicial>? tallas = null,
        string genero = "hombre")
    {
        var (marcaId, categoriaId) = await ReferenciasAsync();
        tallas ??= [new TallaInicial((await TallaIdsAsync(cliente, 40))[0], 1)];
        using var formulario = new MultipartFormDataContent
        {
            { new StringContent(nombre), "nombre" },
            { new StringContent(codigo), "codigo" },
            { new StringContent(marcaId.ToString(CultureInfo.InvariantCulture)), "marcaId" },
            { new StringContent(categoriaId.ToString(CultureInfo.InvariantCulture)), "categoriaId" },
            { new StringContent(genero), "genero" },
            { new StringContent(precioBase), "precioBase" },
            { new StringContent("1.25"), "pesoLb" },
        };
        for (var i = 0; i < tallas.Count; i++)
        {
            formulario.Add(new StringContent(tallas[i].TallaId.ToString(CultureInfo.InvariantCulture)), $"tallas[{i}].tallaId");
            formulario.Add(new StringContent(tallas[i].ExistenciaMinima.ToString(CultureInfo.InvariantCulture)), $"tallas[{i}].existenciaMinima");
            if (tallas[i].CodigoBarras is { } codigoBarras)
            {
                formulario.Add(new StringContent(codigoBarras), $"tallas[{i}].codigoBarras");
            }

            if (tallas[i].OrigenCodigoBarras is { } origen)
            {
                formulario.Add(new StringContent(origen.ToString().ToLowerInvariant()), $"tallas[{i}].origenCodigoBarras");
            }
        }

        if (imagen is not null)
        {
            var archivo = new ByteArrayContent(imagen);
            archivo.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            formulario.Add(archivo, "imagen", "foto.png");
        }

        return await cliente.PostAsync("/api/productos", formulario, CancellationToken);
    }

    /// <summary>Producto creado con las tallas indicadas (por defecto solo la 40), cada una con mínimo 1.</summary>
    private async Task<ProductoDetalle> ProductoAsync(HttpClient cliente, string codigo, string nombre = "Runner", params int[] tallas)
    {
        var numeros = tallas.Length == 0 ? [40] : tallas;
        var iniciales = (await TallaIdsAsync(cliente, numeros)).Select(id => new TallaInicial(id, 1)).ToList();
        var respuesta = await CrearProductoAsync(cliente, codigo, ImagenesDePrueba.Png(400, 300), nombre, tallas: iniciales);
        respuesta.EnsureSuccessStatusCode();
        return await LeerAsync<ProductoDetalle>(respuesta);
    }

    private async Task<(ProductoDetalle Producto, VarianteDetalle Variante)> ProductoConVarianteAsync(
        HttpClient cliente, string codigo, string nombre = "Runner")
    {
        var producto = await ProductoAsync(cliente, codigo, nombre);
        return (producto, producto.Variantes.Single());
    }

    /// <summary>Cuántas fotos hay en el bucket de esta prueba (para comprobar que no quedan huérfanas).</summary>
    private async Task<int> ArchivosEnAlmacenAsync() =>
        (await Servicio<IAmazonS3>().ListObjectsV2Async(new() { BucketName = _bucket }, CancellationToken)).S3Objects?.Count ?? 0;

    /// <summary>Una sola sesión del dueño por prueba: el inicio de sesión tiene límite de peticiones.</summary>
    private async Task<HttpClient> DuenoAsync() => _dueno ??= await ClienteConSesionAsync();

    /// <summary>Marca y categoría para los productos de la prueba, creadas una sola vez.</summary>
    private async Task<(long Marca, long Categoria)> ReferenciasAsync()
    {
        if (_referencias is { } referencias)
        {
            return referencias;
        }

        var dueno = await DuenoAsync();
        _referencias = (await CrearAsync(dueno, "/api/marcas", "Nike"), await CrearAsync(dueno, "/api/categorias", "Deportivo"));
        return _referencias.Value;
    }

    private static async Task<long> CrearAsync(HttpClient cliente, string ruta, string nombre)
    {
        var creada = await cliente.PostAsJsonAsync(ruta, new SolicitudNombre(nombre), Json, CancellationToken);
        creada.EnsureSuccessStatusCode();
        return (await LeerAsync<ElementoCatalogo>(creada)).Id;
    }

    private static async Task<long[]> TallaIdsAsync(HttpClient cliente, params int[] numeros)
    {
        var tallas = await cliente.GetFromJsonAsync<Pagina<TallaResumen>>("/api/tallas", Json, CancellationToken);
        return [.. numeros.Select(numero => tallas!.Elementos.Single(t => t.Numero == numero).Id)];
    }

    private static Task<HttpResponseMessage> AgregarVariantesAsync(HttpClient cliente, long productoId, long[] tallas) =>
        cliente.PostAsJsonAsync(
            $"/api/productos/{productoId}/variantes", new SolicitudAgregarVariantes(tallas, null, 1), Json, CancellationToken);

    private static Task<HttpResponseMessage> ActualizarVarianteAsync(
        HttpClient cliente, long productoId, long varianteId, string sku, string? codigoBarras) =>
        cliente.PutAsJsonAsync(
            $"/api/productos/{productoId}/variantes/{varianteId}",
            new SolicitudVariante(
                sku, codigoBarras, codigoBarras is null ? null : OrigenCodigoBarras.Fabricante, PrecioBase, 1, null, null, null, null),
            Json,
            CancellationToken);

    private static Task<HttpResponseMessage> PublicarAsync(HttpClient cliente, long productoId) =>
        cliente.PutAsJsonAsync($"/api/productos/{productoId}/publicacion", new SolicitudPublicacion(true), Json, CancellationToken);

    private static async Task<ProductoDetalle> DetalleAsync(HttpClient cliente, long productoId) =>
        (await cliente.GetFromJsonAsync<ProductoDetalle>($"/api/productos/{productoId}", Json, CancellationToken))!;

    private static async Task<IReadOnlyList<ProductoResumen>> ListarAsync(HttpClient cliente, string consulta) =>
        (await cliente.GetFromJsonAsync<Pagina<ProductoResumen>>($"/api/productos{consulta}", Json, CancellationToken))!.Elementos;

    private static async Task<string?> CodigoPropuestoAsync(HttpClient cliente, string nombre) =>
        (await cliente.GetFromJsonAsync<CodigoPropuesto>(
            $"/api/productos/codigo-propuesto?nombre={Uri.EscapeDataString(nombre)}", Json, CancellationToken))!.Codigo;

    private static async Task<HttpResponseMessage> AgregarImagenAsync(HttpClient cliente, long productoId)
    {
        using var formulario = new MultipartFormDataContent();
        var archivo = new ByteArrayContent(ImagenesDePrueba.Jpeg(640, 480));
        archivo.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        formulario.Add(archivo, "imagen", "foto.jpg");
        return await cliente.PostAsync($"/api/productos/{productoId}/imagenes", formulario, CancellationToken);
    }
}
