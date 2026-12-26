using Zapateria.Domain.Common;

namespace Zapateria.Domain.Catalogo;

/// <summary>Datos generales de un producto (el modelo de calzado).</summary>
public sealed record DatosProducto(
    string Nombre,
    string Codigo,
    Genero Genero,
    string? Descripcion,
    decimal PrecioBase,
    decimal? PesoLb);

/// <summary>
/// Modelo de calzado con sus variantes (color + talla) e imágenes. Siempre tiene al menos una imagen,
/// nace sin publicar y solo se publica con al menos una variante activa. Nada se borra: se desactiva.
/// </summary>
public sealed class Producto : Entidad
{
    public const int NombreLongitudMaxima = 120;
    public const int DescripcionLongitudMaxima = 2000;
    public const int CodigoLongitudMinima = 2;
    public const int CodigoLongitudMaxima = 10;
    public const decimal PesoMaximoLb = 99.99m;

    /// <summary>Expresión del código del producto (prefijo del SKU), para el CHECK de la base de datos.</summary>
    public const string PatronCodigoSql = "^[A-Z0-9]{2,10}$";

    private readonly List<ProductoVariante> _variantes = [];
    private readonly List<ProductoImagen> _imagenes = [];

    private Producto()
    {
    }

    private Producto(DatosProducto datos, Marca marca, Categoria categoria)
    {
        AsignarDatos(datos, marca, categoria);
        Activo = true;
    }

    public string Nombre { get; private set; } = string.Empty;

    /// <summary>Código corto que inicia el SKU de cada variante (RX en RX-NEG-40). Único en el catálogo.</summary>
    public string Codigo { get; private set; } = string.Empty;

    public long MarcaId { get; private set; }
    public Marca Marca { get; private set; } = null!;
    public long CategoriaId { get; private set; }
    public Categoria Categoria { get; private set; } = null!;
    public Genero Genero { get; private set; }
    public string? Descripcion { get; private set; }

    /// <summary>Precio que se propone al crear variantes. Lo que se cobra es el precio de cada variante.</summary>
    public decimal PrecioBase { get; private set; }

    /// <summary>Opcional; servirá para calcular envíos.</summary>
    public decimal? PesoLb { get; private set; }

    public bool Publicado { get; private set; }
    public DateTime? PublicadoEn { get; private set; }
    public bool Activo { get; private set; }
    public IReadOnlyCollection<ProductoVariante> Variantes => _variantes;
    public IReadOnlyCollection<ProductoImagen> Imagenes => _imagenes;

    /// <summary>Crea el producto con su primera imagen, que queda como principal.</summary>
    public static Resultado<Producto> Crear(
        DatosProducto datos, Marca marca, Categoria categoria, string claveImagen, long? colorImagenId)
    {
        var error = ValidarMarcaYCategoria(marca, categoria, null);
        if (error is not null)
        {
            return error;
        }

        var producto = new Producto(datos, marca, categoria);
        producto.AgregarImagen(claveImagen, colorImagenId);
        return producto;
    }

    public static string NormalizarCodigo(string codigo) => codigo.Trim().ToUpperInvariant();

    public static bool CodigoValido(string? codigo)
    {
        if (codigo is null)
        {
            return false;
        }

        var normalizado = NormalizarCodigo(codigo);
        return normalizado.Length is >= CodigoLongitudMinima and <= CodigoLongitudMaxima
            && normalizado.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c));
    }

    /// <summary>Vacío o mayor que cero, hasta 99.99 lb y con 2 decimales como máximo.</summary>
    public static bool PesoValido(decimal? pesoLb) =>
        pesoLb is null || (pesoLb > 0 && pesoLb <= PesoMaximoLb && decimal.Round(pesoLb.Value, 2) == pesoLb);

    /// <summary>Una marca o categoría desactivada no se puede elegir, pero sí conservar si el producto ya la tenía.</summary>
    public Resultado ActualizarDatos(DatosProducto datos, Marca marca, Categoria categoria)
    {
        var error = ValidarMarcaYCategoria(marca, categoria, this);
        if (error is not null)
        {
            return error;
        }

        AsignarDatos(datos, marca, categoria);
        return Resultado.Exito();
    }

    public Resultado<IReadOnlyList<ProductoVariante>> AgregarVariantes(IReadOnlyCollection<DatosVariante> nuevas)
    {
        var error = ValidarVariantesNuevas(nuevas);
        if (error is not null)
        {
            return error;
        }

        var creadas = nuevas.Select(datos => new ProductoVariante(datos)).ToList();
        _variantes.AddRange(creadas);
        return creadas;
    }

    public Resultado ActualizarVariante(
        long varianteId, string sku, string? codigoBarras, OrigenCodigoBarras? origen, decimal precio, int existenciaMinima, Medidas medidas)
    {
        var variante = BuscarVariante(varianteId);
        if (variante is null)
        {
            return ErroresCatalogo.VarianteNoEncontrada;
        }

        variante.Actualizar(sku, codigoBarras, origen, precio, existenciaMinima, medidas);
        return Resultado.Exito();
    }

    /// <summary>Pone el mismo precio a varias variantes a la vez (por ejemplo, de la talla 37 a la 42).</summary>
    public Resultado CambiarPrecio(IReadOnlyCollection<long> varianteIds, decimal precio)
    {
        var variantes = varianteIds.Select(BuscarVariante).ToList();
        if (variantes.Count == 0 || variantes.Any(v => v is null))
        {
            return ErroresCatalogo.VarianteNoEncontrada;
        }

        variantes.ForEach(v => v!.CambiarPrecio(precio));
        return Resultado.Exito();
    }

    public Resultado ActivarVariante(long varianteId)
    {
        var variante = BuscarVariante(varianteId);
        if (variante is null)
        {
            return ErroresCatalogo.VarianteNoEncontrada;
        }

        var error = ValidarColorYTalla(variante.Color, variante.Talla);
        if (error is not null)
        {
            return error;
        }

        variante.Activar();
        return Resultado.Exito();
    }

    public Resultado DesactivarVariante(long varianteId)
    {
        var variante = BuscarVariante(varianteId);
        if (variante is null)
        {
            return ErroresCatalogo.VarianteNoEncontrada;
        }

        if (Publicado && variante.Activo && _variantes.Count(v => v.Activo) == 1)
        {
            return ErroresCatalogo.UltimaVarianteDePublicado;
        }

        variante.Desactivar();
        return Resultado.Exito();
    }

    /// <summary>Agrega una foto al final. Si no hay principal (por ejemplo, es la primera), queda como principal.</summary>
    public ProductoImagen AgregarImagen(string clave, long? colorId)
    {
        var orden = _imagenes.Count == 0 ? 1 : _imagenes.Max(i => i.Orden) + 1;
        var imagen = new ProductoImagen(clave, colorId, orden);
        _imagenes.Add(imagen);
        if (!_imagenes.Any(i => i.EsPrincipal))
        {
            imagen.MarcarPrincipal(true);
        }

        return imagen;
    }

    public Resultado MarcarImagenPrincipal(long imagenId)
    {
        var imagen = _imagenes.FirstOrDefault(i => i.Id == imagenId);
        if (imagen is null)
        {
            return ErroresCatalogo.ImagenNoEncontrada;
        }

        if (!imagen.Activo)
        {
            return ErroresCatalogo.ImagenInactiva;
        }

        _imagenes.ForEach(i => i.MarcarPrincipal(i == imagen));
        return Resultado.Exito();
    }

    /// <summary>Quita una foto. Nunca la última activa; si era la principal, pasa a serlo la siguiente por orden.</summary>
    public Resultado QuitarImagen(long imagenId)
    {
        var imagen = _imagenes.FirstOrDefault(i => i.Id == imagenId && i.Activo);
        if (imagen is null)
        {
            return ErroresCatalogo.ImagenNoEncontrada;
        }

        if (_imagenes.Count(i => i.Activo) == 1)
        {
            return ErroresCatalogo.UltimaImagen;
        }

        var eraPrincipal = imagen.EsPrincipal;
        imagen.Quitar();
        if (eraPrincipal)
        {
            _imagenes.Where(i => i.Activo).OrderBy(i => i.Orden).First().MarcarPrincipal(true);
        }

        return Resultado.Exito();
    }

    public Resultado Publicar(DateTime ahora)
    {
        if (!Activo)
        {
            return ErroresCatalogo.ProductoInactivo;
        }

        if (!_variantes.Any(v => v.Activo))
        {
            return ErroresCatalogo.PublicarSinVariantes;
        }

        if (!Publicado)
        {
            Publicado = true;
            PublicadoEn = ahora;
        }

        return Resultado.Exito();
    }

    public void Despublicar()
    {
        Publicado = false;
        PublicadoEn = null;
    }

    public void Activar() => Activo = true;

    /// <summary>Un producto desactivado deja de estar en la tienda en línea.</summary>
    public void Desactivar()
    {
        Despublicar();
        Activo = false;
    }

    private static Error? ValidarMarcaYCategoria(Marca marca, Categoria categoria, Producto? actual)
    {
        if (!marca.Activo && actual?.MarcaId != marca.Id)
        {
            return ErroresCatalogo.MarcaInactiva;
        }

        return !categoria.Activo && actual?.CategoriaId != categoria.Id ? ErroresCatalogo.CategoriaInactiva : null;
    }

    private static Error? ValidarColorYTalla(Color color, Talla talla) =>
        !color.Activo ? ErroresCatalogo.ColorInactivo
        : !talla.Activo ? ErroresCatalogo.TallaInactiva
        : null;

    private Error? ValidarVariantesNuevas(IReadOnlyCollection<DatosVariante> nuevas)
    {
        if (nuevas.Count == 0)
        {
            return ErroresCatalogo.SinVariantes;
        }

        var combinaciones = _variantes.Select(v => (v.ColorId, v.TallaId)).ToHashSet();
        var skus = _variantes.Select(v => v.Sku).ToHashSet(StringComparer.Ordinal);
        foreach (var datos in nuevas)
        {
            var error = ValidarColorYTalla(datos.Color, datos.Talla)
                ?? (!combinaciones.Add((datos.Color.Id, datos.Talla.Id)) ? ErroresCatalogo.VarianteRepetida(datos.Color.Nombre, datos.Talla.CodigoParaSku) : null)
                ?? (!skus.Add(Sku.Normalizar(datos.Sku)) ? ErroresCatalogo.SkuRepetido(Sku.Normalizar(datos.Sku)) : null);
            if (error is not null)
            {
                return error;
            }
        }

        return null;
    }

    private ProductoVariante? BuscarVariante(long varianteId) => _variantes.FirstOrDefault(v => v.Id == varianteId);

    private void AsignarDatos(DatosProducto datos, Marca marca, Categoria categoria)
    {
        Nombre = datos.Nombre.Trim();
        Codigo = NormalizarCodigo(datos.Codigo);
        Genero = datos.Genero;
        Descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim();
        PrecioBase = datos.PrecioBase;
        PesoLb = datos.PesoLb;
        Marca = marca;
        MarcaId = marca.Id;
        Categoria = categoria;
        CategoriaId = categoria.Id;
    }
}
