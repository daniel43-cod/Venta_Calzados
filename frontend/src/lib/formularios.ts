import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ErrorApi } from './api.ts'

/**
 * Marca en el formulario los errores por campo que devolvió la API (la validación del servidor manda).
 * Devuelve si marcó alguno; si no, el llamador muestra el mensaje general.
 */
export function marcarErroresDelServidor<T extends FieldValues>(
  error: unknown,
  campos: readonly Path<T>[],
  marcar: UseFormSetError<T>,
): boolean {
  if (!(error instanceof ErrorApi)) {
    return false
  }

  let marcados = 0
  for (const campo of campos) {
    const mensajes = error.errores[campo]
    if (mensajes?.length) {
      marcar(campo, { type: 'server', message: mensajes[0] })
      marcados++
    }
  }
  return marcados > 0
}
