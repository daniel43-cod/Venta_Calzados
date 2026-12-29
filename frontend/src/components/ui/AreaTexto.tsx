import { useId, type ComponentProps } from 'react'

type Props = ComponentProps<'textarea'> & {
  etiqueta: string
  error?: string
  ayuda?: string
}

/** Texto de varias líneas con el mismo aspecto, etiqueta, ayuda y error que los campos de texto. */
export function AreaTexto({ etiqueta, error, ayuda, id, className = '', rows = 4, ...resto }: Props) {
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
      <textarea
        id={idCampo}
        rows={rows}
        aria-invalid={error ? true : undefined}
        aria-describedby={descritoPor}
        className={`w-full resize-y rounded-[10px] border bg-campo px-3 py-2.5 text-[15px] text-tinta placeholder:text-gris/70 focus:border-dorado focus:outline-2 focus:outline-dorado/30 ${
          error ? 'border-red-700' : 'border-borde'
        }`}
        {...resto}
      />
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
