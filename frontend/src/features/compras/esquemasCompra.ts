import { z } from 'zod'
import { hoyEnGuatemala } from '../../lib/fechas.ts'
import { COMPRA_CANTIDAD_MAXIMA, NUMERO_DOCUMENTO_LONGITUD_MAXIMA, PRECIO_MAXIMO } from '../../lib/reglas.ts'
import { montoValido } from '../productos/esquemas.ts'
import type { CompraCompleta, LineaCompra, SolicitudTallaCompra, TallaParaCompra } from './tipos.ts'

const PATRON_FECHA = /^\d{4}-\d{2}-\d{2}$/
const PATRON_ENTERO = /^\d+$/
const MENSAJE_CANTIDAD = `Escribe de 1 a ${COMPRA_CANTIDAD_MAXIMA} pares, o déjalo vacío.`
const MENSAJE_COSTO = 'Escribe el costo de cada par: mayor que cero, con 2 decimales como máximo.'

/** Las mismas reglas que SolicitudCompraValidator y Compra.ActualizarEncabezado: la fecha no puede ser posterior a hoy. */
export const esquemaCompra = z.object({
  proveedorId: z.number({ error: 'Elige el proveedor.' }).int().positive('Elige el proveedor.'),
  fecha: z
    .string()
    .regex(PATRON_FECHA, 'Elige la fecha del documento.')
    // Las dos van como AAAA-MM-DD: compararlas como texto es compararlas como fechas.
    .refine((fecha) => fecha <= hoyEnGuatemala(), 'La fecha no puede ser posterior a hoy.'),
  numeroDocumento: z
    .string()
    .trim()
    .max(NUMERO_DOCUMENTO_LONGITUD_MAXIMA, `Máximo ${NUMERO_DOCUMENTO_LONGITUD_MAXIMA} caracteres.`)
    .transform((texto) => (texto === '' ? null : texto)),
})

export type FormularioCompra = z.input<typeof esquemaCompra>
/** Lo que sale del formulario es la solicitud que espera la API (el documento vacío en null). */
export type DatosCompra = z.output<typeof esquemaCompra>

export function valoresDeCompra(compra?: CompraCompleta): FormularioCompra {
  return {
    proveedorId: compra?.proveedor.id ?? Number.NaN,
    fecha: compra?.fecha ?? hoyEnGuatemala(),
    numeroDocumento: compra?.numeroDocumento ?? '',
  }
}

/** Pares vacíos o en 0: esa talla no va en la compra. */
const sinPares = (cantidad: string) => cantidad === '' || Number(cantidad) === 0

const filaTalla = z
  .object({
    varianteId: z.number(),
    cantidad: z
      .string()
      .trim()
      .refine((c) => sinPares(c) || (PATRON_ENTERO.test(c) && Number(c) <= COMPRA_CANTIDAD_MAXIMA), MENSAJE_CANTIDAD),
    costo: z.string().trim(),
  })
  .refine((fila) => sinPares(fila.cantidad) || montoValido(fila.costo, PRECIO_MAXIMO), { path: ['costo'], message: MENSAJE_COSTO })

/** Las tallas de un producto en la compra: pares y costo (con IVA) de cada una. Mismas reglas que SolicitudTallasCompraValidator. */
export const esquemaTallasCompra = z.object({ tallas: z.array(filaTalla) })

export type FormularioTallasCompra = z.input<typeof esquemaTallasCompra>
export type FilaTallaCompra = FormularioTallasCompra['tallas'][number]

/** Cada talla del producto con lo que ya lleva la compra (vacío si aún no la lleva). */
export function filasDeTallas(tallas: readonly TallaParaCompra[], lineas: readonly LineaCompra[]): FilaTallaCompra[] {
  return tallas.map((talla) => {
    const linea = lineas.find((l) => l.varianteId === talla.varianteId)
    return {
      varianteId: talla.varianteId,
      cantidad: linea ? String(linea.cantidad) : '',
      costo: linea ? linea.costoUnitario.toFixed(2) : '',
    }
  })
}

/**
 * Solo lo que cambia: las tallas con pares, y en 0 las que la compra llevaba y se vaciaron (la API las quita).
 * Las que no llevaba y siguen vacías no se envían.
 */
export function solicitudTallas(filas: readonly FilaTallaCompra[], lineas: readonly LineaCompra[]): SolicitudTallaCompra[] {
  return filas.flatMap((fila) => {
    if (!sinPares(fila.cantidad)) {
      return [{ varianteId: fila.varianteId, cantidad: Number(fila.cantidad), costoUnitario: Number(fila.costo) }]
    }
    const estaba = lineas.some((l) => l.varianteId === fila.varianteId)
    return estaba ? [{ varianteId: fila.varianteId, cantidad: 0, costoUnitario: 0 }] : []
  })
}

/** Se compra más caro de lo que se vende: no se impide (el precio se corrige después), pero se avisa. */
export function costoSuperaPrecio(costo: string | number, precioVenta: number): boolean {
  const valor = Number(costo)
  return Number.isFinite(valor) && valor > precioVenta
}
