import { Check } from 'lucide-react'

type Props = { numero: number; elegida: boolean; alAlternar: () => void }

/** Una talla que se marca o desmarca tocándola (44 px de alto). El estado lo anuncia aria-pressed, no solo el color. */
export function BotonTalla({ numero, elegida, alAlternar }: Props) {
  return (
    <button
      type="button"
      aria-pressed={elegida}
      onClick={alAlternar}
      className={`inline-flex min-h-11 min-w-14 cursor-pointer items-center justify-center gap-1 rounded-xl border-[1.5px] px-3 text-[15px] font-bold tabular-nums transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-dorado ${
        elegida ? 'border-dorado bg-crema text-cafe' : 'border-borde bg-campo text-tinta hover:border-dorado'
      }`}
    >
      {elegida && <Check aria-hidden="true" className="size-4 text-dorado-oscuro" strokeWidth={2.4} />}
      {numero}
    </button>
  )
}
