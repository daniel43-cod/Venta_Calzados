import { BotonTalla } from './BotonTalla.tsx'

export type OpcionTalla = { id: number; numero: number }

type Props = {
  leyenda: string
  /** Ya ordenadas de menor a mayor. */
  opciones: readonly OpcionTalla[]
  elegidas: readonly number[]
  alCambiar: (elegidas: number[]) => void
  error?: string
}

/** Tallas que se marcan tocándolas, con un botón para marcarlas o desmarcarlas todas (por ejemplo, para un precio). */
export function SeleccionTallas({ leyenda, opciones, elegidas, alCambiar, error }: Props) {
  const todas = opciones.length > 0 && opciones.every((o) => elegidas.includes(o.id))
  const alternar = (id: number) => alCambiar(elegidas.includes(id) ? elegidas.filter((e) => e !== id) : [...elegidas, id])

  return (
    <fieldset>
      {/* El legend debe ser hijo directo del fieldset; el texto visible va junto al botón. */}
      <legend className="sr-only">{leyenda}</legend>
      <div className="flex items-center justify-between gap-3">
        <span aria-hidden="true" className="text-[13px] font-semibold text-tinta">
          {leyenda}
        </span>
        <button
          type="button"
          onClick={() => alCambiar(todas ? [] : opciones.map((o) => o.id))}
          className="min-h-11 cursor-pointer rounded-[10px] px-3 text-[13px] font-bold text-dorado-oscuro hover:bg-crema focus-visible:outline-2 focus-visible:outline-dorado"
        >
          {todas ? 'Desmarcar todas' : 'Marcar todas'}
        </button>
      </div>
      <div className="mt-1 flex flex-wrap gap-2">
        {opciones.map((opcion) => (
          <BotonTalla key={opcion.id} numero={opcion.numero} elegida={elegidas.includes(opcion.id)} alAlternar={() => alternar(opcion.id)} />
        ))}
      </div>
      {error && (
        <p role="alert" className="mt-2 text-xs font-semibold text-red-700">
          {error}
        </p>
      )}
    </fieldset>
  )
}
