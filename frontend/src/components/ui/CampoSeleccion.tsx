import { ChevronDown } from 'lucide-react'
import { useId, type ComponentProps } from 'react'

type Props = ComponentProps<'select'> & {
  etiqueta: string
  error?: string
  ayuda?: string
}

/** Lista desplegable con el mismo aspecto que los campos de texto. */
export function CampoSeleccion({ etiqueta, error, ayuda, id, className = '', children, ...resto }: Props) {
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
        <select
          id={idCampo}
          aria-invalid={error ? true : undefined}
          aria-describedby={descritoPor}
          className={`h-11 w-full cursor-pointer appearance-none rounded-[10px] border bg-campo pr-10 pl-3 text-[15px] text-tinta focus:border-dorado focus:outline-2 focus:outline-dorado/30 disabled:cursor-not-allowed disabled:opacity-70 ${
            error ? 'border-red-700' : 'border-borde'
          }`}
          {...resto}
        >
          {children}
        </select>
        <ChevronDown aria-hidden="true" className="pointer-events-none absolute top-1/2 right-3 size-4.5 -translate-y-1/2 text-dorado-oscuro" />
      </div>
      {ayuda && (
        <p id={idAyuda} className="text-xs text-gris">
          {ayuda}
        </p>
      )}
      {error && (
        <p id={idError} className="text-xs font-semibold text-red-700">
          {error}
        </p>
      )}
    </div>
  )
}
