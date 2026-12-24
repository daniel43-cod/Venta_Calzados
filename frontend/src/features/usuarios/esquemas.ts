import { z } from 'zod'
import {
  CONTRASENA_LONGITUD_MAXIMA,
  CONTRASENA_LONGITUD_MINIMA,
  NOMBRE_PERSONA_LONGITUD_MAXIMA,
  NOMBRE_USUARIO_LONGITUD_MAXIMA,
  NOMBRE_USUARIO_LONGITUD_MINIMA,
  PATRON_NOMBRE_USUARIO,
  PATRON_TELEFONO,
  ROL_DESCRIPCION_LONGITUD_MAXIMA,
  ROL_NOMBRE_LONGITUD_MAXIMA,
  TELEFONO_LONGITUD,
} from '../../lib/reglas.ts'

// Mismas reglas y mensajes que Application/Usuarios/ReglasUsuario.cs: el servidor vuelve a validar todo.

const nombrePersona = z
  .string()
  .trim()
  .min(1, 'Es obligatorio.')
  .max(NOMBRE_PERSONA_LONGITUD_MAXIMA, `Debe tener como máximo ${NOMBRE_PERSONA_LONGITUD_MAXIMA} caracteres.`)

const telefono = z.string().trim().regex(PATRON_TELEFONO, `Debe tener exactamente ${TELEFONO_LONGITUD} dígitos, solo números.`)

const nombreUsuario = z
  .string()
  .trim()
  .toLowerCase()
  .regex(
    PATRON_NOMBRE_USUARIO,
    `Debe tener de ${NOMBRE_USUARIO_LONGITUD_MINIMA} a ${NOMBRE_USUARIO_LONGITUD_MAXIMA} caracteres: letras sin tildes, números, punto o guion bajo, sin espacios.`,
  )

export const contrasenaNueva = z
  .string()
  .min(1, 'Es obligatoria.')
  .min(CONTRASENA_LONGITUD_MINIMA, `Debe tener al menos ${CONTRASENA_LONGITUD_MINIMA} caracteres.`)
  .max(CONTRASENA_LONGITUD_MAXIMA, `Debe tener como máximo ${CONTRASENA_LONGITUD_MAXIMA} caracteres.`)

const rolId = z.number({ error: 'Elige un rol.' }).int().positive('Elige un rol.')

const datosUsuario = z.object({ nombre: nombrePersona, apellido: nombrePersona, telefono, nombreUsuario, rolId })

/**
 * Un solo formulario para crear y editar: la contraseña solo se pide (y se valida) al crear.
 * Al editar, la contraseña se cambia aparte con "Restablecer contraseña".
 */
export function esquemaUsuario(modo: 'crear' | 'editar') {
  // La regla va en el propio campo: Zod no corre las reglas del objeto completo si otro campo ya falló,
  // y la persona debe ver todos los errores de una vez.
  const contrasena = z
    .string()
    .optional()
    .superRefine((valor, contexto) => {
      if (modo === 'editar') return
      const resultado = contrasenaNueva.safeParse(valor ?? '')
      if (!resultado.success) {
        contexto.addIssue({ code: 'custom', message: resultado.error.issues[0]?.message ?? 'Es obligatoria.' })
      }
    })
  return datosUsuario.extend({ contrasena })
}

export type DatosUsuario = z.infer<typeof datosUsuario>
export type DatosFormularioUsuario = z.infer<ReturnType<typeof esquemaUsuario>>

export const esquemaRestablecerContrasena = z
  .object({ contrasenaNueva, confirmacion: z.string() })
  .refine((datos) => datos.contrasenaNueva === datos.confirmacion, { path: ['confirmacion'], error: 'Las contraseñas no coinciden.' })

export type DatosRestablecerContrasena = z.infer<typeof esquemaRestablecerContrasena>

// Mismas reglas que Application/Usuarios/Roles/Validadores.cs.
export const esquemaRol = z.object({
  nombre: z.string().trim().min(1, 'Es obligatorio.').max(ROL_NOMBRE_LONGITUD_MAXIMA, `Debe tener como máximo ${ROL_NOMBRE_LONGITUD_MAXIMA} caracteres.`),
  descripcion: z
    .string()
    .trim()
    .max(ROL_DESCRIPCION_LONGITUD_MAXIMA, `Debe tener como máximo ${ROL_DESCRIPCION_LONGITUD_MAXIMA} caracteres.`),
  permisos: z.array(z.string()),
})

export type DatosRol = z.infer<typeof esquemaRol>
