import type { ComponentProps, ReactNode } from 'react'
import { LoaderCircle } from 'lucide-react'
import { useEnLinea } from '../../lib/conexion.ts'

type Variante = 'principal' | 'secundario' | 'fantasma'

const ESTILOS: Record<Variante, string> = {
  principal:
    'border-0 bg-linear-to-b from-[#C99A3E] to-dorado text-tinta shadow-[0_6px_16px_rgba(184,134,43,0.35)] hover:from-dorado hover:to-dorado',
  secundario: 'border-[1.5px] border-dorado bg-white text-dorado-oscuro hover:bg-crema',
  fantasma: 'border-0 bg-transparent text-cafe hover:bg-crema',
}

type Props = ComponentProps<'button'> & {
  variante?: Variante
  icono?: ReactNode
  /** Mientras espera la respuesta: deshabilitado y con indicador. */
  cargando?: boolean
  /** Botones que guardan: se deshabilitan sin conexión (la PWA es de solo lectura). */
  requiereConexion?: boolean
}

/** Clases del botón, también para enlaces que se ven como botón (por ejemplo, "Nuevo producto"). */
export function clasesBoton(variante: Variante = 'principal', extra = ''): string {
  return `inline-flex min-h-11 cursor-pointer items-center justify-center gap-2 rounded-xl px-4.5 text-sm font-bold transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado disabled:cursor-not-allowed disabled:opacity-55 ${ESTILOS[variante]} ${extra}`
}

/** Botón del panel. Mide 44 px de alto como mínimo (objetivo táctil de WCAG 2.2). */
export function Boton({
  variante = 'principal',
  icono,
  cargando = false,
  requiereConexion = false,
  disabled,
  className = '',
  children,
  type = 'button',
  ...resto
}: Props) {
  const enLinea = useEnLinea()
  const bloqueadoSinConexion = requiereConexion && !enLinea

  return (
    <button
      type={type}
      disabled={disabled || cargando || bloqueadoSinConexion}
      aria-busy={cargando || undefined}
      title={bloqueadoSinConexion ? 'Sin conexión: no se pueden guardar cambios' : resto.title}
      className={clasesBoton(variante, className)}
      {...resto}
    >
      {cargando ? <LoaderCircle aria-hidden="true" className="size-4.5 animate-spin" /> : icono}
      {children}
    </button>
  )
}
