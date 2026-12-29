import { Search } from 'lucide-react'
import { BUSQUEDA_LONGITUD_MAXIMA } from '../../lib/reglas.ts'

type Props = {
  valor: string
  alCambiar: (valor: string) => void
  /** Texto oculto que describe qué se busca (para lectores de pantalla). */
  etiqueta: string
  placeholder: string
  /** "numeric" abre el teclado de números en el teléfono (por ejemplo, para buscar una talla). */
  inputMode?: 'numeric'
}

/** Buscador de listados, con la lupa dorada de los bocetos. */
export function Buscador({ valor, alCambiar, etiqueta, placeholder, inputMode }: Props) {
  return (
    <label className="relative block min-w-60 flex-1">
      <span className="sr-only">{etiqueta}</span>
      <Search aria-hidden="true" className="pointer-events-none absolute top-1/2 left-3.5 size-4.5 -translate-y-1/2 text-dorado-oscuro" />
      <input
        type="search"
        inputMode={inputMode}
        value={valor}
        onChange={(evento) => alCambiar(evento.target.value)}
        placeholder={placeholder}
        maxLength={BUSQUEDA_LONGITUD_MAXIMA}
        className="h-11 w-full rounded-xl border-[1.5px] border-borde bg-white pr-3 pl-11 text-[15px] shadow-[0_1px_2px_rgba(26,23,20,0.04)] placeholder:text-gris/80 focus:border-dorado focus:outline-2 focus:outline-dorado/30"
      />
    </label>
  )
}
