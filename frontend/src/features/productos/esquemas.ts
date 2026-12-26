import { z } from 'zod'
import {
  EXISTENCIA_MINIMA_MAXIMA,
  IMAGEN_BYTES_MAXIMOS,
  IMAGEN_MEGABYTES_MAXIMOS,
  PATRON_CODIGO_PRODUCTO,
  PATRON_MONTO,
  PESO_MAXIMO_LB,
  PRECIO_MAXIMO,
  PRODUCTO_CODIGO_LONGITUD_MAXIMA,
  PRODUCTO_CODIGO_LONGITUD_MINIMA,
  PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA,
  PRODUCTO_NOMBRE_LONGITUD_MAXIMA,
  TALLAS_MAXIMAS_POR_LOTE,
  TIPOS_IMAGEN_PERMITIDOS,
} from '../../lib/reglas.ts'
import { ORIGENES_CODIGO_BARRAS, problemaDeCodigoBarras } from './codigoBarras.ts'
import { VALORES_GENERO } from './tipos.ts'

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

const tallaInicial = z.object({
  tallaId: z.number().int().positive(),
  existenciaMinima: z
    .number({ error: 'Escribe la existencia mínima.' })
    .int(MENSAJE_EXISTENCIA)
    .min(0, MENSAJE_EXISTENCIA)
    .max(EXISTENCIA_MINIMA_MAXIMA, MENSAJE_EXISTENCIA),
  /** El de fábrica, si la caja lo trae; vacío = el sistema genera uno interno al guardar. */
  codigoBarras: z
    .string()
    .trim()
    .default('')
    .superRefine((codigo, contexto) => {
      const problema = problemaDeCodigoBarras(codigo)
      if (problema) contexto.addIssue({ code: 'custom', message: problema })
    }),
  /** Si el código lo dio el botón "Generar" (se guarda como generado) o se escribió/escaneó (de fábrica). */
  origenCodigoBarras: z.enum(ORIGENES_CODIGO_BARRAS).default('fabricante'),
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

/** Producto nuevo completo: datos generales, tallas con su existencia mínima y foto principal. */
export const esquemaNuevoProducto = z.object({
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
  descripcion: z
    .string()
    .trim()
    .max(PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA, `Máximo ${PRODUCTO_DESCRIPCION_LONGITUD_MAXIMA} caracteres.`),
  precioBase: z
    .string()
    .trim()
    .refine((valor) => montoValido(valor, PRECIO_MAXIMO), MENSAJE_PRECIO),
  /** Opcional, en libras: vacío es "sin peso". */
  pesoLb: z
    .string()
    .trim()
    .refine((valor) => valor === '' || montoValido(valor, PESO_MAXIMO_LB), MENSAJE_PESO),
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
