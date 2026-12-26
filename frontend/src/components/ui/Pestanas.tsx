import { NavLink } from 'react-router'

export type Pestana = { texto: string; ruta: string }

/** Pestañas de una sección del panel, como en los bocetos: subrayado dorado en la activa. */
export function Pestanas({ pestanas }: { pestanas: readonly Pestana[] }) {
  return (
    <nav aria-label="Pestañas de la sección" className="mb-5 flex gap-1 overflow-x-auto overflow-y-hidden border-b border-borde [scrollbar-width:none]">
      {pestanas.map((pestana) => (
        <NavLink
          key={pestana.ruta}
          to={pestana.ruta}
          end
          className={({ isActive }) =>
            `-mb-px flex min-h-11 shrink-0 items-center border-b-2 px-4 text-[15px] font-semibold no-underline ${
              isActive ? 'border-dorado text-tinta' : 'border-transparent text-gris hover:text-tinta'
            }`
          }
        >
          {pestana.texto}
        </NavLink>
      ))}
    </nav>
  )
}
