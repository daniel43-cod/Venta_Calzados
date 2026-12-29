import { z } from 'zod'
import { AJUSTE_CANTIDAD_MAXIMA, MOTIVO_LONGITUD_MAXIMA } from '../../lib/reglas.ts'
import type { SolicitudAjuste, TipoAjuste } from './tipos.ts'

export const TIPOS_AJUSTE = ['salida', 'entrada', 'conteo'] as const satisfies readonly TipoAjuste[]

/** Las mismas reglas que SolicitudAjusteValidator en la API; el formulario las muestra antes de enviar. */
export const esquemaAjuste = z
  .object({
    tipo: z.enum(TIPOS_AJUSTE),
    cantidad: z
      .number({ error: 'Escribe cuántos pares.' })
      .int('Escribe un número entero de pares.')
      .min(0, 'Escribe cuántos pares.')
      .max(AJUSTE_CANTIDAD_MAXIMA, `Máximo ${AJUSTE_CANTIDAD_MAXIMA} pares.`),
    motivo: z
      .string()
      .trim()
      .min(1, 'Escribe el motivo: queda en el historial.')
      .max(MOTIVO_LONGITUD_MAXIMA, `Máximo ${MOTIVO_LONGITUD_MAXIMA} caracteres.`),
  })
  .refine((datos) => datos.tipo === 'conteo' || datos.cantidad >= 1, { path: ['cantidad'], message: 'Escribe al menos 1 par.' })

export type FormularioAjuste = z.input<typeof esquemaAjuste>
/** Lo que sale del formulario ya es la solicitud que espera la API. */
export type DatosAjuste = z.output<typeof esquemaAjuste> & SolicitudAjuste

/** Pares que quedarán tras el ajuste, para mostrarlo antes de guardar; null si la cantidad aún no es válida. */
export function paresDespues(actuales: number, tipo: TipoAjuste, cantidad: number): number | null {
  if (!Number.isInteger(cantidad) || cantidad < 0) return null
  if (tipo === 'conteo') return cantidad
  return tipo === 'entrada' ? actuales + cantidad : actuales - cantidad
}
