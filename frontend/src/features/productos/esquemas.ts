import { z } from 'zod'
import {
  EXISTENCIA_MINIMA_MAXIMA,
  IMAGEN_BYTES_MAXIMOS,
  IMAGEN_MEGABYTES_MAXIMOS,
  MEDIDA_MAXIMA_CM,
  MEDIDAS_DESCRIPCION_LONGITUD_MAXIMA,
  PATRON_CODIGO_PRODUCTO,
  PATRON_MONTO,
  PATRON_SKU,
  PESO_MAXIMO_LB,
  PRECIO_MAXIMO,
  PRODUCTO_CODIGO_LONGITUD_MAXIMA,
  PRODUCTO_CODIGO_LONGITUD_MINIMA,
  PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA,
  PRODUCTO_NOMBRE_LONGITUD_MAXIMA,
  SKU_LONGITUD_MAXIMA,
  TALLAS_MAXIMAS_POR_LOTE,
  TIPOS_IMAGEN_PERMITIDOS,
} from '../../lib/reglas.ts'
import { ORIGENES_CODIGO_BARRAS, problemaDeCodigoBarras } from './codigoBarras.ts'
import {
  VALORES_GENERO,
  type ProductoDetalle,
  type SolicitudAgregarVariantes,
  type SolicitudPrecioVariantes,
  type SolicitudProducto,
  type SolicitudVariante,
  type VarianteDetalle,
} from './tipos.ts'

// Mismas reglas y mensajes que Application/Catalogo/Productos/Validadores.cs y ErroresImagenes.cs:
// el servidor vuelve a validar todo (y revisa el contenido real de la foto, no solo su tipo).

const MENSAJE_PRECIO = 'El precio debe ser mayor que cero, con 2 decimales como máximo.'
const MENSAJE_PESO = `El peso es opcional; si lo escribes, debe ser mayor que cero y hasta ${PESO_MAXIMO_LB} lb.`
const MENSAJE_EXISTENCIA = `La existencia mínima va de 0 a ${EXISTENCIA_MINIMA_MAXIMA}.`

/** Monto escrito como texto (se envía tal cual, sin pasar por decimales de JavaScript): mayor que cero y hasta el máximo. */
export function montoValido(valor: string, maximo: number): boolean {
  return PATRON_MONTO.test(valor) && Number(valor) > 0 && Number(valor) <= maximo
}

/** Solo el tipo y el peso: el formato real lo revisa el servidor. */
export function problemaDeImagen(archivo: File): string | null {
  if (!(TIPOS_IMAGEN_PERMITIDOS as readonly string[]).includes(archivo.type)) return 'Solo se aceptan fotos JPEG, PNG o WebP.'
  if (archivo.size === 0) return 'El archivo está vacío.'
  if (archivo.size > IMAGEN_BYTES_MAXIMOS) return `La foto pesa más de ${IMAGEN_MEGABYTES_MAXIMOS} MB.`
  return null
}

const MENSAJE_SKU = `El SKU lleva hasta ${SKU_LONGITUD_MAXIMA} letras, números, punto o guion, sin espacios.`
const MENSAJE_MEDIDA = `La medida es opcional; si la escribes, debe ser mayor que cero y hasta ${MEDIDA_MAXIMA_CM} cm, con 2 decimales.`

const existenciaMinima = z
  .number({ error: 'Escribe la existencia mínima.' })
  .int(MENSAJE_EXISTENCIA)
  .min(0, MENSAJE_EXISTENCIA)
  .max(EXISTENCIA_MINIMA_MAXIMA, MENSAJE_EXISTENCIA)

const precio = z
  .string()
  .trim()
  .refine((valor) => montoValido(valor, PRECIO_MAXIMO), MENSAJE_PRECIO)

/** Opcional (vacío); si se escribe, es un monto válido hasta el máximo. */
const montoOpcional = (maximo: number, mensaje: string) =>
  z
    .string()
    .trim()
    .refine((valor) => valor === '' || montoValido(valor, maximo), mensaje)

const codigoBarras = z
  .string()
  .trim()
  .default('')
  .superRefine((codigo, contexto) => {
    const problema = problemaDeCodigoBarras(codigo)
    if (problema) contexto.addIssue({ code: 'custom', message: problema })
  })

/** Si el código lo dio el botón "Generar" (se guarda como generado) o se escribió/escaneó (de fábrica). */
const origenCodigoBarras = z.enum(ORIGENES_CODIGO_BARRAS).default('fabricante')

const textoOpcional = (maximo: number) => z.string().trim().max(maximo, `Máximo ${maximo} caracteres.`)

const tallaInicial = z.object({
  tallaId: z.number().int().positive(),
  existenciaMinima,
  /** El de fábrica, si la caja lo trae; vacío = el sistema genera uno interno al guardar. */
  codigoBarras,
  origenCodigoBarras,
})

export const MENSAJE_CODIGO_EN_OTRA_TALLA = 'Ese código ya lo pusiste en otra talla; cada talla lleva su propio código de barras.'

/** Marca el error en el campo de la talla que repite el código (la primera que lo usa queda bien). */
function codigosSinRepetir(tallas: { codigoBarras: string }[], contexto: z.RefinementCtx): void {
  const vistos = new Set<string>()
  tallas.forEach(({ codigoBarras }, i) => {
    if (codigoBarras === '') return
    if (vistos.has(codigoBarras)) contexto.addIssue({ code: 'custom', path: [i, 'codigoBarras'], message: MENSAJE_CODIGO_EN_OTRA_TALLA })
    vistos.add(codigoBarras)
  })
}

/** Datos generales del producto: los mismos al crearlo y al editarlo, con las mismas reglas. */
export const esquemaDatosProducto = z.object({
  nombre: z
    .string()
    .trim()
    .min(1, 'Escribe el nombre.')
    .max(PRODUCTO_NOMBRE_LONGITUD_MAXIMA, `Máximo ${PRODUCTO_NOMBRE_LONGITUD_MAXIMA} caracteres.`),
  codigo: z
    .string()
    .trim()
    .toUpperCase()
    .regex(
      PATRON_CODIGO_PRODUCTO,
      `El código lleva de ${PRODUCTO_CODIGO_LONGITUD_MINIMA} a ${PRODUCTO_CODIGO_LONGITUD_MAXIMA} letras o números, sin espacios (por ejemplo RX).`,
    ),
  marcaId: z.number({ error: 'Elige una marca.' }).int().positive('Elige una marca.'),
  categoriaId: z.number({ error: 'Elige una categoría.' }).int().positive('Elige una categoría.'),
  genero: z.enum(VALORES_GENERO, { error: 'Elige el género.' }),
  descripcion: textoOpcional(PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA),
  precioBase: precio,
  /** Opcional, en libras: vacío es "sin peso". */
  pesoLb: montoOpcional(PESO_MAXIMO_LB, MENSAJE_PESO),
})

export type FormularioDatosProducto = z.input<typeof esquemaDatosProducto>
export type DatosProducto = z.output<typeof esquemaDatosProducto>

/** Producto nuevo completo: datos generales, tallas con su existencia mínima y foto principal. */
export const esquemaNuevoProducto = esquemaDatosProducto.extend({
  tallas: z
    .array(tallaInicial)
    .min(1, 'Elige al menos una talla.')
    .max(TALLAS_MAXIMAS_POR_LOTE, `Máximo ${TALLAS_MAXIMAS_POR_LOTE} tallas por vez.`)
    .refine((tallas) => new Set(tallas.map((t) => t.tallaId)).size === tallas.length, 'Cada talla va una sola vez.')
    .superRefine(codigosSinRepetir),
  /** En el formulario empieza vacía (null); al validar debe ser un archivo. */
  imagen: z
    .instanceof(File)
    .nullable()
    .pipe(z.instanceof(File, { error: 'Elige la foto principal.' }))
    .superRefine((archivo, contexto) => {
      const problema = problemaDeImagen(archivo)
      if (problema) contexto.addIssue({ code: 'custom', message: problema })
    }),
})

/** Lo que tiene el formulario mientras se llena (la foto empieza vacía). */
export type FormularioNuevoProducto = z.input<typeof esquemaNuevoProducto>
/** Lo que queda después de validar, listo para enviar. */
export type DatosNuevoProducto = z.output<typeof esquemaNuevoProducto>

/**
 * Formulario multipart como lo espera POST /api/productos (SolicitudCrearProducto): las tallas van con índice,
 * tallas[0].tallaId y tallas[0].existenciaMinima. Lo opcional vacío no se envía (llega como null).
 */
export function formularioNuevoProducto(datos: DatosNuevoProducto): FormData {
  const formulario = new FormData()
  formulario.append('nombre', datos.nombre)
  formulario.append('codigo', datos.codigo)
  formulario.append('marcaId', String(datos.marcaId))
  formulario.append('categoriaId', String(datos.categoriaId))
  formulario.append('genero', datos.genero)
  formulario.append('precioBase', datos.precioBase)
  if (datos.descripcion) formulario.append('descripcion', datos.descripcion)
  if (datos.pesoLb) formulario.append('pesoLb', datos.pesoLb)
  datos.tallas.forEach((talla, i) => {
    formulario.append(`tallas[${i}].tallaId`, String(talla.tallaId))
    formulario.append(`tallas[${i}].existenciaMinima`, String(talla.existenciaMinima))
    if (talla.codigoBarras) {
      formulario.append(`tallas[${i}].codigoBarras`, talla.codigoBarras)
      formulario.append(`tallas[${i}].origenCodigoBarras`, talla.origenCodigoBarras)
    }
  })
  formulario.append('imagen', datos.imagen, datos.imagen.name)
  return formulario
}

// ── Detalle del producto ────────────────────────────────────────────────────────────────────────────

/** Un número de la API como se escribe en el formulario; lo que no tiene valor queda vacío. */
const escrito = (valor: number | null) => (valor === null ? '' : String(valor))
/** El dinero siempre con sus 2 decimales, como se ve en el resto del panel. */
const escritoEnQuetzales = (valor: number) => valor.toFixed(2)
const numeroOpcional = (valor: string) => (valor === '' ? null : Number(valor))
const textoONulo = (valor: string) => (valor === '' ? null : valor)

/** Lo que muestra el formulario de datos generales al abrir el detalle (o después de guardar). */
export function valoresDeProducto(producto: ProductoDetalle): FormularioDatosProducto {
  return {
    nombre: producto.nombre,
    codigo: producto.codigo,
    marcaId: producto.marca.id,
    categoriaId: producto.categoria.id,
    genero: producto.genero,
    descripcion: producto.descripcion ?? '',
    precioBase: escritoEnQuetzales(producto.precioBase),
    pesoLb: escrito(producto.pesoLb),
  }
}

export function solicitudProducto(datos: DatosProducto): SolicitudProducto {
  return {
    ...datos,
    descripcion: textoONulo(datos.descripcion),
    precioBase: Number(datos.precioBase),
    pesoLb: numeroOpcional(datos.pesoLb),
  }
}

const medida = montoOpcional(MEDIDA_MAXIMA_CM, MENSAJE_MEDIDA)

/** Una talla del producto: SKU, código de barras, precio, existencia mínima y medidas. La talla misma no cambia. */
export const esquemaVariante = z.object({
  sku: z.string().trim().toUpperCase().regex(PATRON_SKU, MENSAJE_SKU),
  /** Vacío deja la talla sin código de barras. */
  codigoBarras,
  origenCodigoBarras,
  precio,
  existenciaMinima,
  largoPlantillaCm: medida,
  altoCm: medida,
  anchoCm: medida,
  descripcionMedidas: textoOpcional(MEDIDAS_DESCRIPCION_LONGITUD_MAXIMA),
})

export type FormularioVariante = z.input<typeof esquemaVariante>
export type DatosVariante = z.output<typeof esquemaVariante>

export function valoresDeVariante(variante: VarianteDetalle): FormularioVariante {
  return {
    sku: variante.sku,
    codigoBarras: variante.codigoBarras ?? '',
    origenCodigoBarras: variante.origenCodigoBarras === 'generado' ? 'generado' : 'fabricante',
    precio: escritoEnQuetzales(variante.precio),
    existenciaMinima: variante.existenciaMinima,
    largoPlantillaCm: escrito(variante.medidas.largoPlantillaCm),
    altoCm: escrito(variante.medidas.altoCm),
    anchoCm: escrito(variante.medidas.anchoCm),
    descripcionMedidas: variante.medidas.descripcion ?? '',
  }
}

/**
 * Si el código de barras no cambió, conserva su origen (también "a mano", que el formulario no ofrece).
 * Uno nuevo cuenta como de fábrica, salvo que venga del botón "Generar" (decisión del dueño, igual que al crear).
 */
function origenAlGuardar(datos: DatosVariante, original: VarianteDetalle): SolicitudVariante['origenCodigoBarras'] {
  if (datos.codigoBarras === '') return null
  if (datos.codigoBarras === original.codigoBarras) return original.origenCodigoBarras ?? datos.origenCodigoBarras
  return datos.origenCodigoBarras
}

export function solicitudVariante(datos: DatosVariante, original: VarianteDetalle): SolicitudVariante {
  return {
    sku: datos.sku,
    codigoBarras: textoONulo(datos.codigoBarras),
    origenCodigoBarras: origenAlGuardar(datos, original),
    precio: Number(datos.precio),
    existenciaMinima: datos.existenciaMinima,
    largoPlantillaCm: numeroOpcional(datos.largoPlantillaCm),
    altoCm: numeroOpcional(datos.altoCm),
    anchoCm: numeroOpcional(datos.anchoCm),
    descripcionMedidas: textoONulo(datos.descripcionMedidas),
  }
}

const MENSAJE_SIN_TALLAS = 'Elige al menos una talla.'

/** Tallas nuevas para un producto que ya existe: todas con la misma existencia mínima y, si se escribe, el mismo precio. */
export const esquemaAgregarTallas = z.object({
  tallaIds: z.array(z.number().int().positive()).min(1, MENSAJE_SIN_TALLAS).max(TALLAS_MAXIMAS_POR_LOTE),
  /** Vacío: cada talla nueva toma el precio base del producto. */
  precio: montoOpcional(PRECIO_MAXIMO, MENSAJE_PRECIO),
  existenciaMinima,
})

export type FormularioAgregarTallas = z.input<typeof esquemaAgregarTallas>
export type DatosAgregarTallas = z.output<typeof esquemaAgregarTallas>

export function solicitudAgregarTallas(datos: DatosAgregarTallas): SolicitudAgregarVariantes {
  return { tallaIds: datos.tallaIds, precio: numeroOpcional(datos.precio), existenciaMinima: datos.existenciaMinima }
}

/** El mismo precio para varias tallas del producto (por ejemplo, de la 37 a la 42). */
export const esquemaPrecioTallas = z.object({
  varianteIds: z.array(z.number().int().positive()).min(1, MENSAJE_SIN_TALLAS),
  precio,
})

export type FormularioPrecioTallas = z.input<typeof esquemaPrecioTallas>
export type DatosPrecioTallas = z.output<typeof esquemaPrecioTallas>

export function solicitudPrecioTallas(datos: DatosPrecioTallas): SolicitudPrecioVariantes {
  return { varianteIds: datos.varianteIds, precio: Number(datos.precio) }
}
