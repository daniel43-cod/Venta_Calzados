import { Pastilla } from '../../components/ui/Pastilla.tsx'
import { textoExistencia, TONO_EXISTENCIA } from './existencia.ts'
import type { ExistenciaTalla } from './tipos.ts'

type Props = { existencia: ExistenciaTalla; alAbrirHistorial: () => void; contexto: string }

/**
 * Existencia de una talla en pastilla (verde, ámbar o roja). Es un botón: abre el historial de la talla.
 * `contexto` completa el nombre para lectores de pantalla ("Runner X talla 40").
 */
export function PastillaExistencia({ existencia, alAbrirHistorial, contexto }: Props) {
  return (
    <button
      type="button"
      onClick={alAbrirHistorial}
      aria-label={`${contexto}: ${textoExistencia(existencia)}. Ver historial`}
      className="-my-2 inline-flex min-h-11 cursor-pointer items-center rounded-full focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado"
    >
      <Pastilla tono={TONO_EXISTENCIA[existencia.estado]}>{textoExistencia(existencia)}</Pastilla>
    </button>
  )
}
