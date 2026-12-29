import type { LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'

type Props = {
  titulo: string
  icono: LucideIcon
  children: ReactNode
  acciones?: ReactNode
  className?: string
}

/** Tarjeta de los bocetos: esquinas de 16 px, sombra suave e ícono dorado en círculo crema junto al título. */
export function Tarjeta({ titulo, icono: Icono, children, acciones, className = '' }: Props) {
  return (
    <section
      className={`rounded-2xl border border-borde-suave bg-white p-5 shadow-[0_1px_2px_rgba(26,23,20,0.04),0_8px_24px_rgba(26,23,20,0.06)] ${className}`}
    >
      <header className="mb-4 flex flex-wrap items-center gap-2.5">
        <span aria-hidden="true" className="flex size-7.5 items-center justify-center rounded-full bg-crema text-dorado-oscuro">
          <Icono className="size-4" strokeWidth={1.9} />
        </span>
        <h2 className="text-[15px] font-bold">{titulo}</h2>
        {acciones && <div className="ml-auto">{acciones}</div>}
      </header>
      {children}
    </section>
  )
}
