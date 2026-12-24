type Opcion<T extends string> = { valor: T; texto: string }

type Props<T extends string> = {
  etiqueta: string
  opciones: readonly Opcion<T>[]
  valor: T
  alCambiar: (valor: T) => void
}

/** Grupo de botones excluyentes (por ejemplo: Activos · Inactivos · Todos). */
export function Segmentado<T extends string>({ etiqueta, opciones, valor, alCambiar }: Props<T>) {
  return (
    <div role="group" aria-label={etiqueta} className="inline-flex shrink-0 rounded-xl border border-borde bg-campo p-1">
      {opciones.map((opcion) => {
        const elegido = opcion.valor === valor
        return (
          <button
            key={opcion.valor}
            type="button"
            aria-pressed={elegido}
            onClick={() => alCambiar(opcion.valor)}
            className={`min-h-9 cursor-pointer rounded-lg px-3.5 text-sm font-semibold focus-visible:outline-2 focus-visible:outline-dorado ${
              elegido ? 'bg-white text-tinta shadow-[0_1px_3px_rgba(26,23,20,0.12)]' : 'text-gris hover:text-tinta'
            }`}
          >
            {opcion.texto}
          </button>
        )
      })}
    </div>
  )
}
