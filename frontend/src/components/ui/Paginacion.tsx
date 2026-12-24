import { ChevronLeft, ChevronRight } from 'lucide-react'

type Props = {
  pagina: number
  totalPaginas: number
  total: number
  /** "usuario" / "usuarios" para el texto del total. */
  nombres: { uno: string; varios: string }
  alCambiar: (pagina: number) => void
}

/** Pie de un listado: cuántos hay y botones para cambiar de página. */
export function Paginacion({ pagina, totalPaginas, total, nombres, alCambiar }: Props) {
  const clasesBoton =
    'flex size-11 cursor-pointer items-center justify-center rounded-[10px] text-cafe hover:bg-crema focus-visible:outline-2 focus-visible:outline-dorado disabled:cursor-not-allowed disabled:opacity-35'

  return (
    <nav aria-label="Paginación" className="flex items-center justify-between gap-3 border-t border-borde-suave px-4 py-2 text-sm text-gris">
      <span>
        {total} {total === 1 ? nombres.uno : nombres.varios}
      </span>
      {totalPaginas > 1 && (
        <div className="flex items-center gap-1">
          <button type="button" onClick={() => alCambiar(pagina - 1)} disabled={pagina <= 1} aria-label="Página anterior" className={clasesBoton}>
            <ChevronLeft aria-hidden="true" className="size-5" />
          </button>
          <span aria-current="page" className="px-2 font-semibold text-tinta">
            Página {pagina} de {totalPaginas}
          </span>
          <button
            type="button"
            onClick={() => alCambiar(pagina + 1)}
            disabled={pagina >= totalPaginas}
            aria-label="Página siguiente"
            className={clasesBoton}
          >
            <ChevronRight aria-hidden="true" className="size-5" />
          </button>
        </div>
      )}
    </nav>
  )
}
