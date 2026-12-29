import { useState } from 'react'
import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { mensajeDeError } from '../../lib/api.ts'
import { marcarErroresDelServidor } from '../../lib/formularios.ts'
import { notificar } from '../../lib/notificaciones.ts'
import type { ApiCatalogo } from './api.ts'
import type { Nombres } from './ListaCatalogo.tsx'
import type { ConEstado } from './tipos.ts'

type Opciones<D extends FieldValues> = {
  campos: readonly Path<D>[]
  /** Conflictos de la API que pertenecen a un campo (por ejemplo, "marca.nombre_repetido" → nombre). */
  camposPorCodigo: Partial<Record<string, Path<D>>>
  setError: UseFormSetError<D>
  nombres: Nombres
  nombreDe: (datos: D) => string
  alTerminar: () => void
}

/**
 * Guarda un elemento del catálogo: lo crea o lo edita, marca en su campo lo que rechace la API
 * (la validación del servidor manda) y avisa al terminar.
 */
export function useGuardarCatalogo<T extends ConEstado, D extends FieldValues>(
  api: ApiCatalogo<T, D>,
  elemento: T | undefined,
  { campos, camposPorCodigo, setError, nombres, nombreDe, alTerminar }: Opciones<D>,
) {
  const crear = api.useCrear()
  const actualizar = api.useActualizar(elemento?.id ?? 0)
  const [errorGeneral, setErrorGeneral] = useState<string | null>(null)
  const articulo = nombres.femenino ? 'La' : 'El'

  const guardar = async (datos: D) => {
    setErrorGeneral(null)
    try {
      if (elemento) {
        await actualizar.mutateAsync(datos)
        notificar(`${articulo} ${nombres.uno} ${nombreDe(datos)} quedó ${nombres.femenino ? 'guardada' : 'guardado'}.`)
      } else {
        await crear.mutateAsync(datos)
        notificar(`${articulo} ${nombres.uno} ${nombreDe(datos)} quedó ${nombres.femenino ? 'creada' : 'creado'}.`)
      }
      alTerminar()
    } catch (error) {
      if (!marcarErroresDelServidor(error, setError, { campos, camposPorCodigo })) {
        setErrorGeneral(mensajeDeError(error))
      }
    }
  }

  return { guardar, errorGeneral }
}
