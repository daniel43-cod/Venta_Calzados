import type { ReactNode } from 'react'
import { fechaLarga } from '../../lib/fechas.ts'

/** Título de cada pantalla del panel, con la fecha de hoy en hora de Guatemala encima, como en los bocetos. */
export function EncabezadoPagina({ titulo, acciones }: { titulo: string; acciones?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
      <div>
        <p className="text-xs font-semibold tracking-[0.14em] text-dorado-oscuro uppercase">{fechaLarga()}</p>
        <h1 className="mt-0.5 font-serif text-[30px] font-semibold">{titulo}</h1>
      </div>
      {acciones}
    </div>
  )
}
