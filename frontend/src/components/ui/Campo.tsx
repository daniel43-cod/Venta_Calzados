import { useId, useState, type ComponentProps, type KeyboardEvent, type ReactNode } from 'react'
import { Eye, EyeOff, LockKeyhole, type LucideIcon } from 'lucide-react'

type Props = ComponentProps<'input'> & {
  etiqueta: string
  error?: string
  ayuda?: ReactNode
  /** Ícono decorativo al inicio del campo. */
  icono?: LucideIcon
  /** Contenido al final del campo (por ejemplo, el botón de mostrar contraseña). */
  accesorio?: ReactNode
  /** Espacio que deja el campo para el accesorio: un ícono (por defecto) o un botón con texto, como "Generar". */
  anchoAccesorio?: 'icono' | 'texto'
}

const RELLENO_ACCESORIO = { icono: 'pr-12', texto: 'pr-26' } as const

/** Campo de texto con etiqueta visible, ayuda y mensaje de error enlazados para lectores de pantalla. */
export function Campo({ etiqueta, error, ayuda, icono: Icono, accesorio, anchoAccesorio = 'icono', id, className = '', ...resto }: Props) {
  const idGenerado = useId()
  const idCampo = id ?? idGenerado
  const idAyuda = `${idCampo}-ayuda`
  const idError = `${idCampo}-error`
  const descritoPor = [ayuda && idAyuda, error && idError].filter(Boolean).join(' ') || undefined

  return (
    <div className={`flex flex-col gap-1.5 ${className}`}>
      <label htmlFor={idCampo} className="text-[13px] font-semibold text-tinta">
        {etiqueta}
      </label>
      <div className="relative">
        {Icono && (
          <Icono aria-hidden="true" strokeWidth={1.8} className="pointer-events-none absolute top-1/2 left-3.5 size-4.5 -translate-y-1/2 text-dorado-oscuro" />
        )}
        <input
          id={idCampo}
          aria-invalid={error ? true : undefined}
          aria-describedby={descritoPor}
          className={`h-11 w-full rounded-[10px] border bg-campo px-3 text-[15px] text-tinta placeholder:text-gris/70 focus:border-dorado focus:outline-2 focus:outline-dorado/30 ${
            error ? 'border-red-700' : 'border-borde'
          } ${Icono ? 'pl-11' : ''} ${accesorio ? RELLENO_ACCESORIO[anchoAccesorio] : ''}`}
          {...resto}
        />
        {accesorio && <div className="absolute inset-y-0 right-0 flex items-center">{accesorio}</div>}
      </div>
      {ayuda && (
        <div id={idAyuda} aria-live="polite" className="text-xs text-gris">
          {ayuda}
        </div>
      )}
      {error && (
        <p id={idError} className="text-xs font-semibold text-red-700">
          {error}
        </p>
      )}
    </div>
  )
}

type PropsContrasena = Omit<Props, 'type' | 'accesorio' | 'icono'> & {
  /** Para mostrarla desde fuera (por ejemplo, al generarla). Sin esto, el campo decide solo. */
  visible?: boolean
  alCambiarVisible?: (visible: boolean) => void
}

/**
 * Campo de contraseña con candado, botón para mostrarla u ocultarla y aviso de mayúsculas activadas
 * (evita intentos fallidos que terminan en bloqueo).
 */
export function CampoContrasena({ ayuda, onKeyDown, onKeyUp, visible: visibleExterno, alCambiarVisible, ...props }: PropsContrasena) {
  const [visibleInterno, setVisibleInterno] = useState(false)
  const visible = visibleExterno ?? visibleInterno
  const setVisible = (valor: boolean) => {
    setVisibleInterno(valor)
    alCambiarVisible?.(valor)
  }
  const [mayusculas, setMayusculas] = useState(false)
  const Icono = visible ? EyeOff : Eye

  const revisarMayusculas = (evento: KeyboardEvent<HTMLInputElement>) => setMayusculas(evento.getModifierState('CapsLock'))

  return (
    <Campo
      {...props}
      type={visible ? 'text' : 'password'}
      icono={LockKeyhole}
      onKeyDown={(evento) => {
        revisarMayusculas(evento)
        onKeyDown?.(evento)
      }}
      onKeyUp={(evento) => {
        revisarMayusculas(evento)
        onKeyUp?.(evento)
      }}
      ayuda={
        mayusculas ? (
          <span className="font-semibold text-amber-800">Las mayúsculas están activadas.</span>
        ) : (
          ayuda
        )
      }
      accesorio={
        <button
          type="button"
          onClick={() => setVisible(!visible)}
          aria-label={visible ? 'Ocultar contraseña' : 'Mostrar contraseña'}
          aria-pressed={visible}
          className="flex size-11 cursor-pointer items-center justify-center rounded-[10px] text-dorado-oscuro focus-visible:outline-2 focus-visible:outline-dorado"
        >
          <Icono aria-hidden="true" className="size-4.5" />
        </button>
      }
    />
  )
}
