import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ErrorApi } from './api.ts'

type Opciones<T extends FieldValues> = {
  /** Campos del formulario que la API puede señalar en "errors" (mismos nombres en camelCase). */
  campos: readonly Path<T>[]
  /** Errores de negocio que pertenecen a un campo, por su código (por ejemplo, "usuario.telefono_en_uso"). */
  camposPorCodigo?: Partial<Record<string, Path<T>>>
}

/**
 * Marca en el formulario los errores que devolvió la API (la validación del servidor manda) y lleva el foco
 * al primero. Devuelve si marcó alguno; si no, el llamador muestra el mensaje general.
 */
export function marcarErroresDelServidor<T extends FieldValues>(
  error: unknown,
  marcar: UseFormSetError<T>,
  { campos, camposPorCodigo = {} }: Opciones<T>,
): boolean {
  if (!(error instanceof ErrorApi)) {
    return false
  }

  const campoDelCodigo = error.codigo ? camposPorCodigo[error.codigo] : undefined
  if (campoDelCodigo) {
    marcar(campoDelCodigo, { type: 'server', message: error.message }, { shouldFocus: true })
    return true
  }

  let marcados = 0
  for (const campo of campos) {
    const mensajes = error.errores[campo]
    if (mensajes?.length) {
      marcar(campo, { type: 'server', message: mensajes[0] }, { shouldFocus: marcados === 0 })
      marcados++
    }
  }
  return marcados > 0
}
