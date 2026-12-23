import { CircleAlert, CircleCheck, Info, type LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'

type Tono = 'error' | 'exito' | 'info'

const TONOS: Record<Tono, { clases: string; icono: LucideIcon }> = {
  error: { clases: 'border-red-200 bg-red-50 text-red-800', icono: CircleAlert },
  exito: { clases: 'border-green-200 bg-green-50 text-green-800', icono: CircleCheck },
  info: { clases: 'border-borde bg-crema text-cafe', icono: Info },
}

/** Mensaje en línea. Los errores se anuncian de inmediato a los lectores de pantalla. */
export function Aviso({ tono, children }: { tono: Tono; children: ReactNode }) {
  const { clases, icono: Icono } = TONOS[tono]
  return (
    <div role={tono === 'error' ? 'alert' : 'status'} className={`flex items-start gap-2.5 rounded-xl border px-3.5 py-3 text-sm ${clases}`}>
      <Icono aria-hidden="true" className="mt-0.5 size-4.5 shrink-0" />
      <div>{children}</div>
    </div>
  )
}
