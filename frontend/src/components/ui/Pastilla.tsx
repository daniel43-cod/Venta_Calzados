import type { ReactNode } from 'react'

type Tono = 'exito' | 'neutro' | 'dorado'

const TONOS: Record<Tono, { fondo: string; punto: string }> = {
  exito: { fondo: 'bg-green-50 text-green-800', punto: 'bg-green-700' },
  neutro: { fondo: 'bg-[#F1EEEA] text-gris', punto: 'bg-[#A49C93]' },
  dorado: { fondo: 'bg-crema text-cafe', punto: 'bg-dorado' },
}

/** Estado en pastilla, como en los bocetos: punto de color y texto (el color nunca va solo). */
export function Pastilla({ tono, children }: { tono: Tono; children: ReactNode }) {
  const { fondo, punto } = TONOS[tono]
  return (
    <span className={`inline-flex h-7 items-center gap-1.5 rounded-full px-2.5 text-xs font-semibold whitespace-nowrap ${fondo}`}>
      <span aria-hidden="true" className={`size-1.5 rounded-full ${punto}`} />
      {children}
    </span>
  )
}

export function PastillaEstado({ activo }: { activo: boolean }) {
  return <Pastilla tono={activo ? 'exito' : 'neutro'}>{activo ? 'Activo' : 'Inactivo'}</Pastilla>
}
