import { z } from 'zod'
import { CONTRASENA_LONGITUD_MAXIMA, CONTRASENA_LONGITUD_MINIMA } from '../../lib/reglas.ts'

/** Mismas reglas que la API (CambiarMiContrasena): la nueva tiene de 8 a 128 caracteres. */
export const esquemaCambioContrasena = z
  .object({
    contrasenaActual: z.string().min(1, 'Escribe tu contraseña actual.').max(CONTRASENA_LONGITUD_MAXIMA, 'La contraseña es demasiado larga.'),
    contrasenaNueva: z
      .string()
      .min(CONTRASENA_LONGITUD_MINIMA, `Debe tener al menos ${CONTRASENA_LONGITUD_MINIMA} caracteres.`)
      .max(CONTRASENA_LONGITUD_MAXIMA, `Debe tener como máximo ${CONTRASENA_LONGITUD_MAXIMA} caracteres.`),
    confirmacion: z.string(),
  })
  .refine((datos) => datos.contrasenaNueva === datos.confirmacion, {
    path: ['confirmacion'],
    error: 'Las contraseñas no coinciden.',
  })

export type DatosCambioContrasena = z.infer<typeof esquemaCambioContrasena>
