/** Reglas compartidas con la API (Zapateria.Domain). Si cambian allá, cambian aquí. */
export const CONTRASENA_LONGITUD_MINIMA = 8
export const CONTRASENA_LONGITUD_MAXIMA = 128
export const NOMBRE_USUARIO_LONGITUD_MAXIMA = 30

export const ZONA_HORARIA = 'America/Guatemala'

export const NOMBRE_PERSONA_LONGITUD_MAXIMA = 100
export const NOMBRE_USUARIO_LONGITUD_MINIMA = 3
/** Igual que Domain.Common.NombreUsuario.PatronSql: letras sin tildes, números, punto o guion bajo. */
export const PATRON_NOMBRE_USUARIO = /^[a-z0-9._]{3,30}$/
export const TELEFONO_LONGITUD = 8
/** Todo teléfono del sistema: exactamente 8 dígitos, solo números. */
export const PATRON_TELEFONO = /^[0-9]{8}$/

export const ROL_NOMBRE_LONGITUD_MAXIMA = 50
export const ROL_DESCRIPCION_LONGITUD_MAXIMA = 250

export const BUSQUEDA_LONGITUD_MAXIMA = 100
export const TAMANO_PAGINA = 20

// Catálogo (Zapateria.Domain/Catalogo)
export const CATALOGO_NOMBRE_LONGITUD_MAXIMA = 60
export const TALLA_MINIMA = 1
export const TALLA_MAXIMA = 60
/** Las tallas son pocas: se piden todas en una página (el máximo que acepta la API). */
export const TAMANO_PAGINA_MAXIMO = 100

// Productos (Zapateria.Domain/Catalogo/Producto.cs y Application/Catalogo)
export const PRODUCTO_NOMBRE_LONGITUD_MAXIMA = 120
export const PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA = 2000
export const PRODUCTO_CODIGO_LONGITUD_MINIMA = 2
export const PRODUCTO_CODIGO_LONGITUD_MAXIMA = 10
/** Igual que Producto.PatronCodigoSql: de 2 a 10 letras o números, en mayúsculas. */
export const PATRON_CODIGO_PRODUCTO = /^[A-Z0-9]{2,10}$/
export const PESO_MAXIMO_LB = 99.99
/** Igual que Domain.Common.Dinero.Maximo (numeric(12,2)). */
export const PRECIO_MAXIMO = 9_999_999_999.99
/** Montos como se escriben: enteros o con hasta 2 decimales, con punto. */
export const PATRON_MONTO = /^\d+(\.\d{1,2})?$/
export const EXISTENCIA_MINIMA_MAXIMA = 10_000
/** Valor con el que aparece cada talla marcada al crear un producto (decisión del dueño); se puede cambiar. */
export const EXISTENCIA_MINIMA_INICIAL = 1
/** No puede haber más tallas por lote que los números de talla posibles (VariantesNuevas.TallasMaximasPorLote). */
export const TALLAS_MAXIMAS_POR_LOTE = TALLA_MAXIMA - TALLA_MINIMA + 1

// Fotos de productos (Application/Catalogo/Imagenes/ImagenesProducto.cs)
export const IMAGEN_MEGABYTES_MAXIMOS = 10
export const IMAGEN_BYTES_MAXIMOS = IMAGEN_MEGABYTES_MAXIMOS * 1024 * 1024
export const TIPOS_IMAGEN_PERMITIDOS = ['image/jpeg', 'image/png', 'image/webp'] as const

// Códigos de barras (Zapateria.Domain/Catalogo/CodigoBarras.cs)
export const CODIGO_BARRAS_LONGITUD_MINIMA = 8
export const CODIGO_BARRAS_LONGITUD_MAXIMA = 14
export const LONGITUD_EAN13 = 13
/** Fotos activas que puede tener un producto (GestionImagenesProducto.ImagenesActivasMaximas). */
export const IMAGENES_POR_PRODUCTO_MAXIMAS = 10

// Variantes (Zapateria.Domain/Catalogo/Sku.cs y Medidas.cs)
export const SKU_LONGITUD_MAXIMA = 30
/** Igual que Sku.PatronSql: letras, números, punto o guion, en mayúsculas y sin espacios. */
export const PATRON_SKU = /^[A-Z0-9.-]{1,30}$/
export const MEDIDA_MAXIMA_CM = 100
export const MEDIDAS_DESCRIPCION_LONGITUD_MAXIMA = 200

// Inventario (Zapateria.Domain/Inventario)
/** Existencia.CantidadMaximaPorAjuste. */
export const AJUSTE_CANTIDAD_MAXIMA = 9_999
/** MovimientoInventario.MotivoLongitudMaxima. */
export const MOTIVO_LONGITUD_MAXIMA = 250

// Compras (Zapateria.Domain/Compras/Proveedor.cs y Compra.cs)
export const PROVEEDOR_NOMBRE_LONGITUD_MAXIMA = 120
export const CORREO_LONGITUD_MAXIMA = 254
export const DIRECCION_LONGITUD_MAXIMA = 250
/** Compra.NumeroDocumentoLongitudMaxima: número de factura o envío del proveedor. */
export const NUMERO_DOCUMENTO_LONGITUD_MAXIMA = 60
/** Compra.CantidadMaximaPorTalla. */
export const COMPRA_CANTIDAD_MAXIMA = 9_999
