import type { LucideIcon } from 'lucide-react'
import type { ComponentProps } from 'react'
import { useEnLinea } from '../../lib/conexion.ts'

type Props = Omit<ComponentProps<'button'>, 'children'> & {
  icono: LucideIcon
  /** Texto para lectores de pantalla y tooltip. */
  etiqueta: string
  requiereConexion?: boolean
  peligro?: boolean
}

/** Botón solo con ícono, de 44 px, para las acciones de cada fila. */
export function BotonIcono({ icono: Icono, etiqueta, requiereConexion = false, peligro = false, disabled, className = '', title, ...resto }: Props) {
  const enLinea = useEnLinea()
  const bloqueado = requiereConexion && !enLinea

  return (
    <button
      type="button"
      aria-label={etiqueta}
      title={bloqueado ? 'Sin conexión: no se pueden guardar cambios' : (title ?? etiqueta)}
      disabled={disabled || bloqueado}
      className={`flex size-11 shrink-0 cursor-pointer items-center justify-center rounded-[10px] focus-visible:outline-2 focus-visible:outline-dorado disabled:cursor-not-allowed disabled:opacity-40 ${
        peligro ? 'text-red-700 hover:bg-red-50' : 'text-cafe hover:bg-crema'
      } ${className}`}
      {...resto}
    >
      <Icono aria-hidden="true" className="size-4.5" strokeWidth={1.8} />
    </button>
  )
}
