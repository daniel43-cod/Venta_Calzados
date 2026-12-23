import { z } from 'zod'
import { CONTRASENA_LONGITUD_MAXIMA, NOMBRE_USUARIO_LONGITUD_MAXIMA } from '../../lib/reglas.ts'

/** Al iniciar sesión solo se exige que vengan los datos: las reglas de formato no deben dar pistas. */
export const esquemaInicioSesion = z.object({
  nombreUsuario: z.string().trim().min(1, 'Escribe tu nombre de usuario.').max(NOMBRE_USUARIO_LONGITUD_MAXIMA, 'El nombre de usuario es demasiado largo.'),
  contrasena: z.string().min(1, 'Escribe tu contraseña.').max(CONTRASENA_LONGITUD_MAXIMA, 'La contraseña es demasiado larga.'),
})

export type DatosFormularioInicioSesion = z.infer<typeof esquemaInicioSesion>
