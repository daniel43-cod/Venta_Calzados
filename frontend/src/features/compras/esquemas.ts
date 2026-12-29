import { z } from 'zod'
import {
  CORREO_LONGITUD_MAXIMA,
  DIRECCION_LONGITUD_MAXIMA,
  PATRON_TELEFONO,
  PROVEEDOR_NOMBRE_LONGITUD_MAXIMA,
  TELEFONO_LONGITUD,
} from '../../lib/reglas.ts'
import { nitValido } from './nit.ts'
import type { ProveedorResumen } from './tipos.ts'

/** Algo@algo.algo sin espacios, como en la API: atrapa errores de dedo. */
const PATRON_CORREO = /^[^\s@]+@[^\s@]+\.[^\s@]*[^\s@.]$/

/** Opcional: vacío se envía como null; si se escribe, debe cumplir la regla. */
const opcional = (valido: (texto: string) => boolean, mensaje: string, maximo?: number) =>
  z
    .string()
    .trim()
    .refine((texto) => texto === '' || maximo === undefined || texto.length <= maximo, `Máximo ${maximo ?? 0} caracteres.`)
    .refine((texto) => texto === '' || valido(texto), mensaje)
    .transform((texto) => (texto === '' ? null : texto))

/** Las mismas reglas que SolicitudProveedorValidator en la API. Solo el nombre es obligatorio. */
export const esquemaProveedor = z.object({
  nombre: z
    .string()
    .trim()
    .min(1, 'Escribe el nombre.')
    .max(PROVEEDOR_NOMBRE_LONGITUD_MAXIMA, `Máximo ${PROVEEDOR_NOMBRE_LONGITUD_MAXIMA} caracteres.`),
  nit: opcional(nitValido, 'El NIT no es válido: revisa los números y el dígito verificador (el último, que puede ser K).'),
  telefono: opcional((t) => PATRON_TELEFONO.test(t), `Debe tener exactamente ${TELEFONO_LONGITUD} dígitos, solo números.`),
  correo: opcional((c) => PATRON_CORREO.test(c), 'Escribe un correo válido, por ejemplo ventas@proveedor.com.', CORREO_LONGITUD_MAXIMA),
  direccion: opcional(() => true, '', DIRECCION_LONGITUD_MAXIMA),
})

export type FormularioProveedor = z.input<typeof esquemaProveedor>
/** Lo que sale del formulario es la solicitud que espera la API (lo vacío en null). */
export type DatosProveedor = z.output<typeof esquemaProveedor>

export function valoresDeProveedor(proveedor?: ProveedorResumen): FormularioProveedor {
  return {
    nombre: proveedor?.nombre ?? '',
    nit: proveedor?.nit ?? '',
    telefono: proveedor?.telefono ?? '',
    correo: proveedor?.correo ?? '',
    direccion: proveedor?.direccion ?? '',
  }
}
