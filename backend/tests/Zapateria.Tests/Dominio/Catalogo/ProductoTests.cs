using Zapateria.Domain.Catalogo;

namespace Zapateria.Tests.Dominio.Catalogo;

public class ProductoTests
{
    private static readonly DateTime Ahora = new(2026, 12, 24, 18, 0, 0, DateTimeKind.Utc);

    private readonly Marca _marca = new("Nike") { Id = 1 };
    private readonly Categoria _categoria = new("Deportivo") { Id = 1 };
    private readonly Color _negro = new("Negro", "NEG", "#1A1A1A") { Id = 1 };
    private readonly Color _blanco = new("Blanco", "BLA", "#FFFFFF") { Id = 2 };
    private readonly Talla _t40 = new(SistemaTalla.Eu, "40", 40) { Id = 1 };
    private readonly Talla _t41 = new(SistemaTalla.Eu, "41", 41) { Id = 2 };

    [Fact]
    public void Nace_sin_publicar_activo_y_con_su_primera_imagen_como_principal()
    {
        var producto = CrearProducto();

        Assert.False(producto.Publicado);
        Assert.Null(producto.PublicadoEn);
        Assert.True(producto.Activo);
        var imagen = Assert.Single(producto.Imagenes);
        Assert.True(imagen.EsPrincipal);
        Assert.Equal("RX", producto.Codigo);
    }

    [Fact]
    public void No_se_crea_con_una_marca_desactivada()
    {
        _marca.Desactivar();

        var resultado = Producto.Crear(Datos(), _marca, _categoria, "productos/a", null);

        Assert.Equal(ErroresCatalogo.MarcaInactiva, resultado.Error);
    }

    [Fact]
    public void No_se_crea_con_una_categoria_desactivada()
    {
        _categoria.Desactivar();

        var resultado = Producto.Crear(Datos(), _marca, _categoria, "productos/a", null);

        Assert.Equal(ErroresCatalogo.CategoriaInactiva, resultado.Error);
    }

    [Fact]
    public void Conserva_su_marca_aunque_se_haya_desactivado_despues()
    {
        var producto = CrearProducto();
        _marca.Desactivar();

        var resultado = producto.ActualizarDatos(Datos() with { Nombre = "Runner X2" }, _marca, _categoria);

        Assert.True(resultado.EsExito);
        Assert.Equal("Runner X2", producto.Nombre);
    }

    [Fact]
    public void No_se_cambia_a_otra_marca_desactivada()
    {
        var producto = CrearProducto();
        var otra = new Marca("Adidas") { Id = 2 };
        otra.Desactivar();

        var resultado = producto.ActualizarDatos(Datos(), otra, _categoria);

        Assert.Equal(ErroresCatalogo.MarcaInactiva, resultado.Error);
    }

    [Fact]
    public void Agrega_varias_variantes_a_la_vez_cada_una_con_su_precio()
    {
        var producto = CrearProducto();

        var resultado = producto.AgregarVariantes([Variante(_negro, _t40, 100m), Variante(_negro, _t41, 150m)]);

        Assert.True(resultado.EsExito);
        Assert.Equal([100m, 150m], producto.Variantes.Select(v => v.Precio));
        Assert.All(producto.Variantes, v => Assert.True(v.Activo));
    }

    [Fact]
    public void No_repite_la_misma_combinacion_de_color_y_talla()
    {
        var producto = CrearProducto();
        producto.AgregarVariantes([Variante(_negro, _t40)]);

        var resultado = producto.AgregarVariantes([Variante(_negro, _t40, sku: "OTRO-SKU")]);

        Assert.Equal("variante.repetida", resultado.Error?.Codigo);
        Assert.Single(producto.Variantes);
    }

    [Fact]
    public void No_repite_la_combinacion_dentro_del_mismo_lote_y_no_agrega_nada()
    {
        var producto = CrearProducto();

        var resultado = producto.AgregarVariantes([Variante(_negro, _t40), Variante(_negro, _t40, sku: "OTRO")]);

        Assert.Equal("variante.repetida", resultado.Error?.Codigo);
        Assert.Empty(producto.Variantes);
    }

    [Fact]
    public void No_repite_el_sku_dentro_del_producto()
    {
        var producto = CrearProducto();

        var resultado = producto.AgregarVariantes([Variante(_negro, _t40, sku: "rx-1"), Variante(_blanco, _t40, sku: "RX-1")]);

        Assert.Equal("variante.sku_repetido", resultado.Error?.Codigo);
    }

    [Fact]
    public void No_agrega_variantes_con_un_color_o_una_talla_desactivados()
    {
        var producto = CrearProducto();
        _blanco.Desactivar();
        _t41.Desactivar();

        Assert.Equal(ErroresCatalogo.ColorInactivo, producto.AgregarVariantes([Variante(_blanco, _t40)]).Error);
        Assert.Equal(ErroresCatalogo.TallaInactiva, producto.AgregarVariantes([Variante(_negro, _t41)]).Error);
    }

    [Fact]
    public void Una_lista_vacia_de_variantes_es_un_error()
    {
        Assert.Equal(ErroresCatalogo.SinVariantes, CrearProducto().AgregarVariantes([]).Error);
    }

    [Fact]
    public void Sin_codigo_de_barras_no_guarda_su_origen()
    {
        var producto = CrearProducto();

        producto.AgregarVariantes([Variante(_negro, _t40) with { CodigoBarras = "  ", OrigenCodigoBarras = OrigenCodigoBarras.Manual }]);

        var variante = Assert.Single(producto.Variantes);
        Assert.Null(variante.CodigoBarras);
        Assert.Null(variante.OrigenCodigoBarras);
    }

    [Fact]
    public void Cambia_el_precio_de_un_rango_de_variantes_a_la_vez()
    {
        var producto = ProductoConVariantes();
        var ids = producto.Variantes.Select(v => v.Id).ToList();

        var resultado = producto.CambiarPrecio(ids, 175m);

        Assert.True(resultado.EsExito);
        Assert.All(producto.Variantes, v => Assert.Equal(175m, v.Precio));
    }

    [Fact]
    public void No_cambia_precios_si_alguna_variante_no_es_del_producto()
    {
        var producto = ProductoConVariantes();

        var resultado = producto.CambiarPrecio([producto.Variantes.First().Id, 999], 175m);

        Assert.Equal(ErroresCatalogo.VarianteNoEncontrada, resultado.Error);
        Assert.DoesNotContain(producto.Variantes, v => v.Precio == 175m);
    }

    [Fact]
    public void Solo_se_publica_con_al_menos_una_variante_activa()
    {
        var producto = CrearProducto();

        Assert.Equal(ErroresCatalogo.PublicarSinVariantes, producto.Publicar(Ahora).Error);
        Assert.False(producto.Publicado);
    }

    [Fact]
    public void Al_publicar_guarda_la_fecha_y_al_despublicar_la_quita()
    {
        var producto = ProductoConVariantes();

        Assert.True(producto.Publicar(Ahora).EsExito);
        Assert.True(producto.Publicado);
        Assert.Equal(Ahora, producto.PublicadoEn);

        producto.Despublicar();
        Assert.False(producto.Publicado);
        Assert.Null(producto.PublicadoEn);
    }

    [Fact]
    public void Publicar_dos_veces_conserva_la_fecha_original()
    {
        var producto = ProductoConVariantes();
        producto.Publicar(Ahora);

        producto.Publicar(Ahora.AddDays(1));

        Assert.Equal(Ahora, producto.PublicadoEn);
    }

    [Fact]
    public void Un_producto_desactivado_no_se_publica_y_al_desactivarse_se_despublica()
    {
        var producto = ProductoConVariantes();
        producto.Publicar(Ahora);

        producto.Desactivar();

        Assert.False(producto.Publicado);
        Assert.Equal(ErroresCatalogo.ProductoInactivo, producto.Publicar(Ahora).Error);
    }

    [Fact]
    public void No_se_desactiva_la_ultima_variante_activa_de_un_producto_publicado()
    {
        var producto = ProductoConVariantes();
        var (primera, segunda) = (producto.Variantes.First(), producto.Variantes.Last());
        producto.Publicar(Ahora);

        Assert.True(producto.DesactivarVariante(primera.Id).EsExito);
        Assert.Equal(ErroresCatalogo.UltimaVarianteDePublicado, producto.DesactivarVariante(segunda.Id).Error);
        Assert.True(segunda.Activo);
    }

    [Fact]
    public void Sin_publicar_se_pueden_desactivar_todas_las_variantes()
    {
        var producto = ProductoConVariantes();

        foreach (var variante in producto.Variantes)
        {
            Assert.True(producto.DesactivarVariante(variante.Id).EsExito);
        }

        Assert.All(producto.Variantes, v => Assert.False(v.Activo));
    }

    [Fact]
    public void No_se_activa_una_variante_si_su_color_esta_desactivado()
    {
        var producto = ProductoConVariantes();
        var variante = producto.Variantes.First();
        producto.DesactivarVariante(variante.Id);
        _negro.Desactivar();

        Assert.Equal(ErroresCatalogo.ColorInactivo, producto.ActivarVariante(variante.Id).Error);
    }

    [Fact]
    public void Las_imagenes_nuevas_van_al_final_y_no_quitan_la_principal()
    {
        var producto = CrearProducto();

        var segunda = producto.AgregarImagen("productos/b", _negro.Id);

        Assert.Equal(2, segunda.Orden);
        Assert.False(segunda.EsPrincipal);
        Assert.Equal(_negro.Id, segunda.ColorId);
    }

    [Fact]
    public void Solo_hay_una_imagen_principal()
    {
        var producto = ProductoConImagenes(3);
        var tercera = producto.Imagenes.Last();

        Assert.True(producto.MarcarImagenPrincipal(tercera.Id).EsExito);

        Assert.Equal(tercera, Assert.Single(producto.Imagenes, i => i.EsPrincipal));
    }

    [Fact]
    public void Nunca_se_quita_la_ultima_imagen_activa()
    {
        var producto = ProductoConImagenes(1);

        Assert.Equal(ErroresCatalogo.UltimaImagen, producto.QuitarImagen(producto.Imagenes.Single().Id).Error);
    }

    [Fact]
    public void Si_se_quita_la_principal_pasa_a_serlo_la_siguiente_activa()
    {
        var producto = ProductoConImagenes(3);
        var (primera, segunda) = (producto.Imagenes.ElementAt(0), producto.Imagenes.ElementAt(1));

        Assert.True(producto.QuitarImagen(primera.Id).EsExito);

        Assert.False(primera.Activo);
        Assert.False(primera.EsPrincipal);
        Assert.True(segunda.EsPrincipal);
    }

    [Fact]
    public void Una_imagen_quitada_no_puede_ser_principal()
    {
        var producto = ProductoConImagenes(2);
        var segunda = producto.Imagenes.Last();
        producto.QuitarImagen(segunda.Id);

        Assert.Equal(ErroresCatalogo.ImagenInactiva, producto.MarcarImagenPrincipal(segunda.Id).Error);
    }

    [Theory]
    [InlineData("rx", true)]
    [InlineData("RUNNER2026", true)]
    [InlineData("R", false)]
    [InlineData("RUNNER20261", false)]
    [InlineData("R-X", false)]
    public void Valida_el_codigo_del_producto(string codigo, bool esperado)
    {
        Assert.Equal(esperado, Producto.CodigoValido(codigo));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("1.5", true)]
    [InlineData("0", false)]
    [InlineData("100", false)]
    [InlineData("1.555", false)]
    public void El_peso_es_opcional_y_si_viene_debe_ser_razonable(string? peso, bool esperado)
    {
        var valor = peso is null ? (decimal?)null : decimal.Parse(peso, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(esperado, Producto.PesoValido(valor));
    }

    private static DatosProducto Datos() => new("Runner X", "rx", Genero.Unisex, "Tenis para correr", 450m, null);

    private Producto CrearProducto() => Producto.Crear(Datos(), _marca, _categoria, "productos/a", null).Valor;

    private static DatosVariante Variante(Color color, Talla talla, decimal precio = 450m, string? sku = null) =>
        new(color, talla, sku ?? Sku.Proponer("RX", color.Abreviatura, talla.CodigoParaSku), null, null, precio, 2, Medidas.Ninguna);

    /// <summary>Producto con dos variantes a las que se les da id, como si ya estuvieran guardadas.</summary>
    private Producto ProductoConVariantes()
    {
        var producto = CrearProducto();
        var variantes = producto.AgregarVariantes([Variante(_negro, _t40), Variante(_negro, _t41)]).Valor;
        for (var i = 0; i < variantes.Count; i++)
        {
            variantes[i].Id = i + 1;
        }

        return producto;
    }

    private Producto ProductoConImagenes(int cantidad)
    {
        var producto = CrearProducto();
        for (var i = 1; i < cantidad; i++)
        {
            producto.AgregarImagen($"productos/{i}", null);
        }

        var id = 1;
        foreach (var imagen in producto.Imagenes)
        {
            imagen.Id = id++;
        }

        return producto;
    }
}
