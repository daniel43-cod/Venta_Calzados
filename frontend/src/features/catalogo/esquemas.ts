import { z } from 'zod'
import {
  CATALOGO_NOMBRE_LONGITUD_MAXIMA,
  TALLA_MAXIMA,
  TALLA_MINIMA,
} from '../../lib/reglas.ts'

// Mismas reglas que Application/Catalogo/Basicos/Validadores.cs: el servidor vuelve a validar todo.

const nombre = (longitudMaxima: number) =>
  z.string().trim().min(1, 'Escribe el nombre.').max(longitudMaxima, `Máximo ${longitudMaxima} caracteres.`)

/** Marca o categoría. */
export const esquemaNombre = z.object({ nombre: nombre(CATALOGO_NOMBRE_LONGITUD_MAXIMA) })
export type DatosNombre = z.infer<typeof esquemaNombre>

const mensajeTalla = `La talla es un número entero de ${TALLA_MINIMA} a ${TALLA_MAXIMA}, sin decimales.`

export const esquemaTalla = z.object({
  numero: z.number({ error: 'Escribe la talla.' }).int(mensajeTalla).min(TALLA_MINIMA, mensajeTalla).max(TALLA_MAXIMA, mensajeTalla),
})
export type DatosTalla = z.infer<typeof esquemaTalla>
